# Intwo Pulse — Implementation & Deployment Playbook

**Version:** 1.0 · **Target audience:** Solution Architect + full-stack engineering team · **Dev environment:** Windows 11 + Cursor AI + GitHub
**Product:** Mobile-first extension of Microsoft Dynamics 365 Finance & Supply Chain Management (D365 F&SCM), starting with Purchase Requisitions.

> This playbook is written to be executed in order. Each phase is self-contained and ends with a **Cursor AI Prompt** you can paste verbatim. Read **Phase 0** before writing any code — three of the choices in the original brief will create real technical debt or block App Store submission if taken literally.

---

## Phase 0 — Decision Log & Risk Register (read first)

The brief asked me to challenge design decisions rather than rubber-stamp them. Here is where the implementation deviates from the brief, and why. Everything else in the brief stands.

### 0.1 Corrected technology choices

| Brief said | Use instead | Reason |
|---|---|---|
| .NET 9 | **.NET 10 (LTS)** | .NET 9 is *Standard*-Term Support and reaches end of support on **10 Nov 2026** — the same day as .NET 8. .NET 10 is LTS, supported to **Nov 2028**. A commercial SaaS / AppSource offering must not ship on a runtime that EOLs within months. .NET 10 is a drop-in for everything the brief describes (minimal APIs, EF Core, OBO). |
| Expo SDK 52+ | **Expo SDK 56** (RN 0.85, React 19.2) | SDK 52 predates the React Native New Architecture becoming the default and the Hermes v1 engine. SDK 56 is current, New Arch is default, and you get materially faster cold starts and smaller bundles for free. Pin to SDK 56 and treat the SDK as a managed, upgradable dependency. |
| EF Core 9 | **EF Core 10** | Matches the .NET 10 LTS line. |

### 0.2 The MSAL / Expo Go conflict — the most important risk in this project

**The brief asks for two things that are mutually exclusive as written:** "use Expo Go for the fastest feedback loop" **and** "use `react-native-msal` for native multi-tenant auth."

- `react-native-msal` ships a native iOS/Android module and an Expo **config plugin**. Native modules **cannot run in Expo Go** — Expo Go only contains the prebuilt set of native modules Expo ships. The moment you add `react-native-msal`, Expo Go stops being able to run your app and you must use a **development build** (`npx expo run:android` / EAS dev build).
- On top of that, `react-native-msal` on iOS has a known App Store rejection: Apple rejects the generic `msauth` URL scheme; you need a **bundle-id-specific** redirect scheme injected via a custom config plugin during prebuild, or `eas submit` fails delivery validation. This bites teams late, at submission time.

**Resolution — front-door auth via `expo-auth-session` (Authorization Code + PKCE), not native MSAL:**

For *this* architecture the mobile app does **not** need to talk to D365 directly. It only needs an access token scoped to **your own Intwo API**. The backend then performs On-Behalf-Of (OBO) to reach each customer's D365. That means the mobile app is a standard OAuth2 **public client** doing auth-code-with-PKCE against the Microsoft identity platform — which `expo-auth-session` does cleanly, **works in Expo Go**, uses the system browser (so it honours the tenant's Conditional Access and federated/SSO sessions), and has no native module and no `msauth` scheme problem.

Keep `react-native-msal` as a **documented fallback** for one scenario only: a customer's Conditional Access requires **broker-based** device-compliance/managed-device attestation (Microsoft Authenticator broker). If you hit that, migrate that build to a development build with `react-native-msal`. Architect the auth layer behind an interface (`IAuthProvider`) from day one so swapping the provider is a one-file change. This is detailed in Phase 6.

### 0.3 D365 workflow submission is not a simple OData write

The standard D365 F&SCM OData entities (`PurchaseRequisitionHeaders`, `PurchaseRequisitionLines`) let you **read and write fields**, but writing a record does **not** submit it to workflow, and you **cannot transition workflow state** (`Submit`, `Approve`, `Reject`, `Recall`) through CRUD on those entities. Workflow actions must go through a **custom X++ service** (a `SysOperation`/custom service group exposed as an OData action) or a Power Platform custom connector. This is squarely in your wheelhouse — Phase 4 specifies the minimal custom service contract (`IntwoPulsePRService.submitToWorkflow`, `.takeAction`) you'll publish in the D365 environment. Plan this as a **D365-side deliverable** that ships alongside the backend, not an afterthought.

### 0.4 Multi-tenant OBO requires per-customer admin consent

OBO to a customer's D365 is not free of onboarding friction. For each customer tenant, a **Global Admin in that tenant must grant admin consent** to your multi-tenant Intwo API app registration for the **Dynamics ERP** delegated permission (`user_impersonation`). This is a one-time step per customer and must be part of the documented onboarding runbook (Phase 3). There is no way around tenant admin consent for a delegated cross-tenant resource. Surface this in the admin portal as an onboarding checklist item with a generated admin-consent URL.

### 0.5 Hosting — App Service over Container Apps for v1

Use **Azure App Service (Linux)** for the API and **Azure Static Web Apps** for the React admin portal. Container Apps is justified only when you need KEDA event-scaling, Dapr, or independent microservice scaling — none of which this MVP has. Document Container Apps as the scale-out path; don't pay its operational complexity now. **Azure API Management** is real value (versioning, throttling, external exposure for AppSource) but is a non-trivial cost; the brief includes it, so Phase 9 sets it up, but it's flagged as deferrable to GA if budget is tight (the API enforces its own rate limiting in the interim).

### 0.6 Consolidated risk register

| # | Risk | Severity | Mitigation | Phase |
|---|---|---|---|---|
| R1 | `react-native-msal` breaks Expo Go | High | Use `expo-auth-session` (PKCE) for front-door auth | 6 |
| R2 | iOS `msauth` scheme App Store rejection | High | Avoided by R1; if MSAL needed, custom config plugin for bundle-specific scheme | 6,10 |
| R3 | .NET 9 EOL Nov 2026 | High | Ship on .NET 10 LTS | 1,2 |
| R4 | Workflow state can't be set via OData | High | Custom X++ service for workflow actions | 4 |
| R5 | Per-tenant admin consent missed → 403s | Medium | Onboarding runbook + admin-consent URL generator in portal | 3 |
| R6 | OBO needs confidential-client credential | Medium | Certificate in Key Vault, read via Managed Identity (no secrets in code) | 2,9 |
| R7 | User valid in Entra but not in D365 → silent 401 | Medium | Access-validation guard checks SystemUsers entity before serving data | 3,4 |
| R8 | Single shared DB tenant-bleed | Medium | EF global query filters on `CustomerId`; integration tests assert isolation | 2 |
| R9 | D365 OData throttling (priority-based throttling) | Medium | Backend retry w/ Polly + honour `Retry-After`; cache metadata | 4 |
| R10 | EAS Build minutes / cost at scale | Low | Budget EAS plan; OTA (EAS Update) for JS-only changes | 9,10 |

---

## Phase 1 — Foundation & Architecture

### 1.1 Final technology stack

| Layer | Technology | Version | Notes |
|---|---|---|---|
| Mobile | React Native + TypeScript + Expo | Expo SDK 56 / RN 0.85 | New Architecture, Hermes v1, Expo Router |
| Mobile auth | `expo-auth-session` (Auth Code + PKCE) | latest | Public client; token for Intwo API scope only |
| Secure token storage | `expo-secure-store` | latest | Keychain (iOS) / Keystore (Android) |
| Web portal | React + TypeScript + Vite + `@azure/msal-react` | React 19 | SPA, hosted on Static Web Apps |
| Backend | ASP.NET Core Minimal API | **.NET 10 (LTS)** | Confidential client; OBO to D365 |
| ORM | EF Core 10 | 10.x | Global query filters for tenant isolation |
| Database | Azure SQL Database | General Purpose, serverless | Single DB, shared schema, `CustomerId` discriminator |
| Auth platform | Microsoft Entra ID | Multi-tenant app registrations (2: API + SPA + mobile public client) | |
| Secrets | Azure Key Vault | — | Cert for OBO; connection strings; accessed via Managed Identity |
| Hosting (API) | Azure App Service (Linux) | — | Container Apps documented as scale path |
| Hosting (portal) | Azure Static Web Apps | — | |
| Gateway | Azure API Management | Consumption/Basic v2 | Versioning, throttling, AppSource exposure |
| Telemetry | Application Insights + Azure Monitor | — | Distributed tracing, OpenTelemetry |
| CI/CD | GitHub Actions | — | Build/test/deploy; Bicep for infra |
| D365 integration | OData + custom X++ service | F&SCM | OBO server-side; custom service for workflow actions |

**App registration topology (important):** you need a clean separation:
- **`Intwo Pulse API`** (confidential, multi-tenant) — exposes scope `api://<api-app-id>/access_as_user`; holds the **Dynamics ERP** delegated permission used for OBO. Credential = certificate in Key Vault.
- **`Intwo Pulse Mobile`** (public client, multi-tenant) — requests `api://<api-app-id>/access_as_user`. Redirect URIs include the Expo proxy URI for dev and the native scheme for production.
- **`Intwo Pulse Portal`** (SPA, multi-tenant) — requests `api://<api-app-id>/access_as_user` + `User.Read`.

Splitting these keeps the mobile/SPA public clients from ever holding D365 permissions directly — only the backend confidential client touches D365.

### 1.2 High-level architecture

```mermaid
flowchart TB
  subgraph Client
    M[Mobile App\nExpo / RN\nexpo-auth-session]
    P[Admin Portal\nReact SPA\nmsal-react]
  end

  subgraph Entra[Microsoft Entra ID - multi-tenant]
    AR[(App Registrations:\nAPI / Mobile / Portal)]
  end

  subgraph Azure
    APIM[Azure API Management]
    API[Intwo Pulse API\n.NET 10 App Service]
    KV[(Key Vault\nOBO cert + secrets)]
    SQL[(Azure SQL\nshared schema)]
    AI[Application Insights]
  end

  subgraph CustomerTenant[Per-customer Entra tenant]
    D365[(D365 F&SCM\nOData + custom service)]
  end

  M -->|1. Auth Code + PKCE| Entra
  P -->|Auth Code + PKCE| Entra
  M -->|2. Bearer token for api://.../access_as_user| APIM --> API
  P --> APIM
  API -->|3. OBO exchange| Entra
  API -->|cert| KV
  API -->|4. tenant-scoped OBO token| D365
  API --> SQL
  API -.telemetry.-> AI
```

**Request flow (the only flow that matters for security review):**
1. Mobile/portal authenticates the user against their **home tenant** (multi-tenant endpoint `/organizations`), gets an access token whose audience is the **Intwo API**.
2. Token hits APIM → API. API validates issuer/audience/signature. The token's `tid` (tenant id) + `oid` (object id) identify the user.
3. API looks up the user in its own DB → resolves `CustomerId` → resolves that customer's D365 environment URL + tenant.
4. API performs **OBO**: exchanges the incoming user token for a token whose audience is `https://<customer-d365>.operations.dynamics.com`, using its certificate credential.
5. Before serving data, API calls the D365 `SystemUsers`/`DataManagementEntities` to confirm the user is **active in that environment**. If not → 403 with a clear message.
6. API calls D365 OData / custom service, transforms, returns to client.

No D365 credentials are ever stored; no D365 token ever reaches the device.

### 1.3 Multi-tenant database schema

Design decision: **single database, shared schema, tenant discriminator (`CustomerId`)** with EF Core **global query filters** enforcing isolation at the ORM layer. This is the right cost/complexity point for an early SaaS. The path to per-tenant DB (for a customer that contractually demands physical isolation) is preserved because all access already goes through a tenant-resolution service.

```sql
-- ============ Tenancy & identity ============
CREATE TABLE Customers (
    CustomerId        UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    Name              NVARCHAR(200)    NOT NULL,
    IsActive          BIT              NOT NULL DEFAULT 1,
    CreatedUtc        DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME(),
    ModifiedUtc       DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE CustomerDynamicsConfigs (
    ConfigId          UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    CustomerId        UNIQUEIDENTIFIER NOT NULL REFERENCES Customers(CustomerId),
    EntraTenantId     NVARCHAR(64)     NOT NULL,                 -- customer's Entra tenant (for OBO authority)
    EnvironmentUrl    NVARCHAR(400)    NOT NULL,                 -- https://contoso.operations.dynamics.com
    DefaultLegalEntity NVARCHAR(20)    NULL,                     -- e.g. USMF
    AdminConsentGranted BIT            NOT NULL DEFAULT 0,        -- tracked from onboarding
    IsActive          BIT              NOT NULL DEFAULT 1,
    CreatedUtc        DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_CustomerEnv UNIQUE (CustomerId, EnvironmentUrl)
);

CREATE TABLE Users (
    UserId            UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    EntraObjectId     NVARCHAR(64)     NOT NULL,                 -- oid claim
    EntraTenantId     NVARCHAR(64)     NOT NULL,                 -- tid claim (user's home tenant)
    Email             NVARCHAR(320)    NOT NULL,
    DisplayName       NVARCHAR(200)    NULL,
    Status            TINYINT          NOT NULL DEFAULT 0,       -- 0 Pending,1 Approved,2 Disabled,3 Rejected
    IsIntwoAdmin      BIT              NOT NULL DEFAULT 0,
    CustomerId        UNIQUEIDENTIFIER NULL REFERENCES Customers(CustomerId),
    CreatedUtc        DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME(),
    ApprovedUtc       DATETIME2        NULL,
    ApprovedByUserId  UNIQUEIDENTIFIER NULL,
    CONSTRAINT UQ_UserIdentity UNIQUE (EntraTenantId, EntraObjectId)
);

-- A user may be entitled to specific legal entities within their customer's environment
CREATE TABLE UserLegalEntities (
    UserLegalEntityId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    UserId            UNIQUEIDENTIFIER NOT NULL REFERENCES Users(UserId),
    LegalEntity       NVARCHAR(20)     NOT NULL,                 -- DataAreaId
    CONSTRAINT UQ_UserLE UNIQUE (UserId, LegalEntity)
);

-- Feature/permission flags, designed so future modules need no schema change
CREATE TABLE FeatureFlags (
    FeatureFlagId     UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    UserId            UNIQUEIDENTIFIER NOT NULL REFERENCES Users(UserId),
    FeatureKey        NVARCHAR(80)     NOT NULL,                 -- e.g. 'purchase-requisitions'
    IsEnabled         BIT              NOT NULL DEFAULT 1,
    CONSTRAINT UQ_UserFeature UNIQUE (UserId, FeatureKey)
);

-- ============ Audit (no PII beyond identifiers) ============
CREATE TABLE AuditEvents (
    AuditEventId      BIGINT IDENTITY  PRIMARY KEY,
    CustomerId        UNIQUEIDENTIFIER NULL,
    UserId            UNIQUEIDENTIFIER NULL,
    Action            NVARCHAR(120)    NOT NULL,
    TargetType        NVARCHAR(80)     NULL,
    TargetId          NVARCHAR(120)    NULL,
    Detail            NVARCHAR(MAX)    NULL,
    CreatedUtc        DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE INDEX IX_Users_Customer    ON Users(CustomerId) WHERE CustomerId IS NOT NULL;
CREATE INDEX IX_Config_Customer   ON CustomerDynamicsConfigs(CustomerId);
CREATE INDEX IX_Audit_Customer    ON AuditEvents(CustomerId, CreatedUtc DESC);
```

**Note on Purchase Requisition storage:** PR data is *not* persisted in Intwo SQL. The mobile app reads/writes PRs **live against D365** through the backend (D365 is the system of record). Intwo SQL stores only tenancy, identity, entitlements, and audit. This avoids a data-sync problem you don't want to own and keeps you out of scope for replicating financial data. The only PR-adjacent thing you might cache is **read-only metadata** (procurement categories, units, currencies) per environment with a short TTL — see Phase 4.

### 1.4 Security model summary

- **Front-door:** OAuth2 Auth Code + PKCE, multi-tenant. Tokens validated for issuer (`https://login.microsoftonline.com/{tid}/v2.0`), audience (`api://<api-app-id>`), signature, expiry.
- **D365:** OBO confidential-client flow, certificate credential stored in Key Vault, read at startup via **system-assigned Managed Identity**. No secrets in `appsettings` or source.
- **Authorization:** custom middleware/endpoint filter enforces the four-gate check (approved + assigned customer + feature enabled + active D365 user) — Phase 3.
- **Transport:** TLS 1.2+ end to end; HSTS; APIM enforces.
- **Data isolation:** EF global query filter on `CustomerId`; the tenant context is set from the validated token, never from a request body/header.

### 1.5 CI/CD architecture

- **Repo layout:** monorepo with `apps/api`, `apps/portal`, `apps/mobile`, `infra` (Bicep), `.github/workflows`.
- **Branching:** trunk-based with short-lived feature branches; PR gates run build + unit tests + lint.
- **Pipelines:** `api-ci`, `portal-ci`, `mobile-ci` (EAS), `infra-deploy`. Deploys to **dev → staging → prod** App Service slots with manual approval gate before prod.
- **Infra as code:** Bicep modules per resource; `what-if` on PR, apply on merge to main.

### 1.6 Solution folder structure

```
intwo-pulse/
├─ apps/
│  ├─ api/                         # .NET 10 solution
│  │  ├─ IntwoPulse.Api/          # Minimal API host
│  │  ├─ IntwoPulse.Application/  # Use cases, DTOs, interfaces
│  │  ├─ IntwoPulse.Domain/       # Entities, enums, domain rules
│  │  ├─ IntwoPulse.Infrastructure/ # EF Core, D365 client, Key Vault, OBO
│  │  └─ IntwoPulse.Tests/        # xUnit
│  ├─ portal/                      # React + Vite + TS admin portal
│  └─ mobile/                      # Expo + RN + TS
├─ infra/                          # Bicep modules
├─ d365/                           # X++ custom service source + deployment notes
├─ docs/                           # Onboarding runbook, ADRs
├─ .github/workflows/
├─ IntwoPulse.sln
└─ README.md
```

> **Cursor AI Prompt — Phase 1 (scaffolding)**
>
> ```
> You are scaffolding a multi-project monorepo on Windows 11. Create the following structure exactly, using the .NET 10 SDK and Node 22 LTS. Do NOT write feature code yet — only scaffolding, project files, and empty class/folder placeholders with TODO comments.
>
> 1. Create the root folder `intwo-pulse` with subfolders: apps/api, apps/portal, apps/mobile, infra, d365, docs, .github/workflows.
> 2. In apps/api create a .NET 10 solution `IntwoPulse.sln` with these projects, all targeting net10.0, nullable enabled, ImplicitUsings enabled, TreatWarningsAsErrors true:
>    - IntwoPulse.Api (webapi, minimal API, no controllers)
>    - IntwoPulse.Application (classlib)
>    - IntwoPulse.Domain (classlib)
>    - IntwoPulse.Infrastructure (classlib)
>    - IntwoPulse.Tests (xunit)
>    Wire project references: Api -> Application, Infrastructure; Application -> Domain; Infrastructure -> Application, Domain; Tests -> all.
> 3. Add a Directory.Build.props at apps/api enforcing LangVersion latest, nullable enable, analysis level latest-recommended.
> 4. In apps/portal scaffold a Vite React-TS app named "portal".
> 5. In apps/mobile scaffold an Expo SDK 56 TypeScript app using `npx create-expo-app@latest mobile --template`.
> 6. Add a root README.md summarizing the architecture and a docs/ADR-0001-architecture.md placeholder.
> 7. Create empty Bicep files in infra/: main.bicep, sql.bicep, keyvault.bicep, appservice.bicep, staticwebapp.bicep, apim.bicep, monitoring.bicep.
> 8. Add a .gitignore covering .NET, Node, Expo, and Bicep.
> Provide the exact Windows PowerShell commands to run, in order, and the file contents for every file you create.
> ```


---

## Phase 2 — Backend API: Foundation

### 2.1 Project structure (Clean-ish layering, not over-engineered)

```
IntwoPulse.Api/
├─ Program.cs                  # composition root, middleware pipeline
├─ Endpoints/                  # one file per feature group, mapped via extension methods
│  ├─ HealthEndpoints.cs
│  ├─ AuthEndpoints.cs
│  ├─ AdminEndpoints.cs
│  └─ PurchaseRequisitionEndpoints.cs
├─ Filters/                    # endpoint filters (access guard, validation)
├─ Middleware/                 # global exception handler, tenant context
└─ appsettings.json
IntwoPulse.Application/
├─ Abstractions/               # IAccessValidator, ID365Client, ITenantResolver, IObOTokenService
├─ Dtos/
└─ Features/                   # use-case handlers
IntwoPulse.Domain/
├─ Entities/                   # Customer, User, CustomerDynamicsConfig, ...
└─ Enums/                      # UserStatus, WorkflowStatus
IntwoPulse.Infrastructure/
├─ Persistence/                # AppDbContext, configurations, migrations
├─ Dynamics/                   # D365 typed client, OBO service
├─ Security/                   # KeyVault cert provider
└─ DependencyInjection.cs
```

### 2.2 EF Core models & multi-tenant DbContext

Domain entities mirror Phase 1 SQL. The critical piece is the **global query filter** keyed off an `ITenantContext` that is populated *only* from the validated token:

```csharp
// IntwoPulse.Application/Abstractions/ITenantContext.cs
public interface ITenantContext
{
    Guid? CustomerId { get; }
    string EntraTenantId { get; }
    string EntraObjectId { get; }
    bool IsIntwoAdmin { get; }
    void Set(Guid? customerId, string tenantId, string objectId, bool isAdmin);
}

// IntwoPulse.Infrastructure/Persistence/AppDbContext.cs
public sealed class AppDbContext(DbContextOptions<AppDbContext> opt, ITenantContext tenant)
    : DbContext(opt)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerDynamicsConfig> DynamicsConfigs => Set<CustomerDynamicsConfig>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserLegalEntity> UserLegalEntities => Set<UserLegalEntity>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Tenant isolation. Intwo admins bypass the filter (they manage all tenants).
        // CustomerId is NEVER taken from request input — only from ITenantContext set by the auth pipeline.
        b.Entity<User>().HasQueryFilter(u =>
            tenant.IsIntwoAdmin || u.CustomerId == tenant.CustomerId);
        b.Entity<CustomerDynamicsConfig>().HasQueryFilter(c =>
            tenant.IsIntwoAdmin || c.CustomerId == tenant.CustomerId);
        b.Entity<FeatureFlag>().HasQueryFilter(f =>
            tenant.IsIntwoAdmin || f.User.CustomerId == tenant.CustomerId);
    }
}
```

> **Why a filter and not a separate schema?** It keeps one migration set, one connection pool, and lets you assert isolation in tests. The integration test in Phase 8 (`Tenant_A_cannot_read_Tenant_B`) is your regression guard against the classic SaaS data-bleed bug (R8).

### 2.3 Key Vault integration via Managed Identity

No client secrets in config. The OBO **certificate** and the SQL connection string live in Key Vault; the App Service reads them with its **system-assigned managed identity**.

```csharp
// Program.cs (excerpt)
var kvUri = builder.Configuration["KeyVault:Uri"];
if (!string.IsNullOrEmpty(kvUri))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(kvUri),
        new DefaultAzureCredential()); // MI in Azure, az-cli/VS locally
}
```

The OBO confidential client is built with the certificate, not a secret:

```csharp
// Infrastructure/Security/CertificateProvider.cs
public sealed class CertificateProvider(SecretClient secrets) // or CertificateClient
{
    public async Task<X509Certificate2> GetObOCertAsync(CancellationToken ct)
    {
        // Certificate stored in Key Vault; pulled as a secret (PFX base64) or via CertificateClient.
        KeyVaultSecret s = await secrets.GetSecretAsync("intwo-obo-cert", cancellationToken: ct);
        return X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(s.Value), null);
    }
}
```

### 2.4 Cross-cutting: exception handling, logging, health, versioning

```csharp
// Program.cs (core pipeline, abbreviated but complete in intent)
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .UseAzureMonitor(); // Application Insights via the Azure Monitor distro

builder.Services.AddProblemDetails(); // RFC 7807 responses
builder.Services.AddDbContext<AppDbContext>((sp, o) =>
    o.UseSqlServer(sp.GetRequiredService<IConfiguration>().GetConnectionString("Sql"),
        sql => sql.EnableRetryOnFailure())); // transient-fault resilience for Azure SQL
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddInfrastructure(builder.Configuration); // DI extension
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>()
    .AddCheck<KeyVaultHealthCheck>("keyvault");

// API versioning via URL segment: /api/v1/...
builder.Services.AddApiVersioning(o =>
{
    o.DefaultApiVersion = new ApiVersion(1, 0);
    o.AssumeDefaultVersionWhenUnspecified = true;
    o.ReportApiVersions = true;
}).AddApiExplorer();

var app = builder.Build();

app.UseExceptionHandler();          // maps unhandled -> ProblemDetails, logs with trace id
app.UseHsts();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantContextMiddleware>(); // sets ITenantContext from validated claims

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/startup");
app.MapAuthEndpoints();
app.MapAdminEndpoints();
app.MapPurchaseRequisitionEndpoints();

app.Run();
```

The global exception handler never leaks internal detail to clients — it returns a `ProblemDetails` with a correlation id, and the full exception goes to App Insights keyed by that id.

> **Cursor AI Prompt — Phase 2**
>
> ```
> Implement the .NET 10 backend foundation for IntwoPulse.Api following Clean-ish layering (Api/Application/Domain/Infrastructure).
>
> Domain: create entities Customer, CustomerDynamicsConfig, User, UserLegalEntity, FeatureFlag, AuditEvent and enums UserStatus (Pending, Approved, Disabled, Rejected) and WorkflowStatus (Draft, Submitted, InReview, Approved, Rejected). Match the SQL schema I will paste below.
>
> Infrastructure:
> - AppDbContext with EF Core 10, IEntityTypeConfiguration<T> per entity, and GLOBAL QUERY FILTERS on User, CustomerDynamicsConfig, FeatureFlag keyed off an injected ITenantContext (IsIntwoAdmin bypasses). CustomerId must come only from ITenantContext, never request input.
> - DefaultAzureCredential-based Key Vault configuration provider.
> - CertificateProvider that loads a PFX from Key Vault using X509CertificateLoader.
> - A DependencyInjection.AddInfrastructure(config) extension.
>
> Api/Program.cs: configure OpenTelemetry+Azure Monitor, ProblemDetails, AddDbContext with EnableRetryOnFailure, health checks (live/ready/startup + DbContext + a KeyVaultHealthCheck), Asp.Versioning URL-segment versioning defaulting to 1.0, a global exception handler that returns ProblemDetails with a correlation id and logs full detail to App Insights, HSTS, HTTPS redirect, and a TenantContextMiddleware placeholder.
>
> Add xUnit test scaffolding. Do not implement auth or D365 yet — leave clearly marked TODOs. Use file-scoped namespaces, primary constructors, nullable reference types, and required members. Paste the full content of every file and the EF migration command for Windows PowerShell.
>
> SCHEMA:
> <paste the Phase 1 SQL block here>
> ```

---

## Phase 3 — Backend API: Authentication & User Management

### 3.1 Multi-tenant Entra ID authentication

```csharp
// Program.cs (auth registration)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

// appsettings.json
"AzureAd": {
  "Instance": "https://login.microsoftonline.com/",
  "TenantId": "organizations",        // multi-tenant: accept any work/school tenant
  "ClientId": "<intwo-pulse-api-app-id>",
  "Audience": "api://<intwo-pulse-api-app-id>"
}
```

`Microsoft.Identity.Web` validates issuer against the multi-tenant metadata. Because `TenantId=organizations`, **you must add an issuer validator** that only accepts tenants you've onboarded (otherwise any Entra tenant on earth can get a valid token). Validate `tid` against `CustomerDynamicsConfigs.EntraTenantId` ∪ known Intwo-admin tenant:

```csharp
builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
{
    o.TokenValidationParameters.IssuerValidator = (issuer, token, p) =>
    {
        // Allow only issuers whose tenant is registered (resolved from a cached allow-list).
        // Unknown tenant -> throw SecurityTokenInvalidIssuerException.
        return AllowedIssuerValidator.Validate(issuer);
    };
});
```

> **R-flag:** forgetting this validator is a common multi-tenant SaaS vulnerability. A valid Microsoft-signed token from an un-onboarded tenant should still be rejected at the issuer stage, before any DB lookup.

### 3.2 TenantContextMiddleware — populates isolation context

```csharp
public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task Invoke(HttpContext ctx, ITenantContext tenant, AppDbContext db)
    {
        if (ctx.User.Identity?.IsAuthenticated == true)
        {
            var oid = ctx.User.GetObjectId();         // from Microsoft.Identity.Web
            var tid = ctx.User.GetTenantId();
            // Admin bypass first so admin lookups aren't filtered.
            var isAdmin = await db.Users.IgnoreQueryFilters()
                .AnyAsync(u => u.EntraObjectId == oid && u.EntraTenantId == tid && u.IsIntwoAdmin);
            var user = await db.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.EntraObjectId == oid && u.EntraTenantId == tid);
            tenant.Set(user?.CustomerId, tid!, oid!, isAdmin);
        }
        await next(ctx);
    }
}
```

### 3.3 First-time registration endpoint

```csharp
// POST /api/v1/me/register  — called once after first Microsoft sign-in
// Creates a Pending user from the validated token claims. Idempotent.
app.MapPost("/api/v1/me/register", async (ClaimsPrincipal user, AppDbContext db, ct) =>
{
    var oid = user.GetObjectId(); var tid = user.GetTenantId();
    var existing = await db.Users.IgnoreQueryFilters()
        .FirstOrDefaultAsync(u => u.EntraObjectId == oid && u.EntraTenantId == tid, ct);
    if (existing is not null)
        return Results.Ok(UserProfileDto.From(existing)); // idempotent

    var entity = new User {
        EntraObjectId = oid!, EntraTenantId = tid!,
        Email = user.FindFirstValue("preferred_username") ?? user.FindFirstValue(ClaimTypes.Email)!,
        DisplayName = user.FindFirstValue("name"),
        Status = UserStatus.Pending
    };
    db.Users.Add(entity);
    await db.SaveChangesAsync(ct);
    return Results.Ok(UserProfileDto.From(entity));
}).RequireAuthorization();
```

### 3.4 The access-validation guard (four-gate check)

This is the security heart of the product. Implemented as a reusable **endpoint filter** so any data endpoint just adds `.AddEndpointFilter<AccessGuardFilter>()`.

```csharp
public sealed class AccessGuardFilter(AppDbContext db, ID365Client d365, ITenantContext tenant)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        // Gate 1: approved in Intwo
        var user = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.EntraObjectId == tenant.EntraObjectId
                                   && u.EntraTenantId == tenant.EntraTenantId);
        if (user is null || user.Status != UserStatus.Approved)
            return Problem(403, "Your account is awaiting Intwo approval.");

        // Gate 2: assigned to a customer
        if (user.CustomerId is null)
            return Problem(403, "Your account is not yet assigned to an organization.");

        // Gate 3: feature enabled (resolved from the route's required feature key)
        var feature = ctx.HttpContext.GetEndpoint()?.Metadata.GetMetadata<RequiredFeature>();
        if (feature is not null &&
            !await db.FeatureFlags.AnyAsync(f => f.UserId == user.UserId
                && f.FeatureKey == feature.Key && f.IsEnabled))
            return Problem(403, "This feature is not enabled for your account.");

        // Gate 4: active user in the customer's D365 environment
        if (!await d365.IsUserActiveAsync(user, ctx.HttpContext.RequestAborted))
            return Problem(403, "You are not an active user in your organization's Dynamics 365 environment.");

        return await next(ctx);
    }
    static IResult Problem(int code, string msg) =>
        Results.Problem(detail: msg, statusCode: code, title: "Access denied");
}
```

### 3.5 Admin portal API endpoints

| Method | Route | Purpose | Auth |
|---|---|---|---|
| GET | `/api/v1/admin/users` | List registered users (filter by status) | Intwo admin |
| POST | `/api/v1/admin/users/{id}/approve` | Approve a user | Intwo admin |
| POST | `/api/v1/admin/users/{id}/disable` | Disable a user | Intwo admin |
| POST | `/api/v1/admin/users/{id}/assign-customer` | Assign user → customer | Intwo admin |
| PUT | `/api/v1/admin/users/{id}/legal-entities` | Set entitled legal entities | Intwo admin |
| PUT | `/api/v1/admin/users/{id}/features` | Toggle feature flags | Intwo admin |
| GET/POST/PUT | `/api/v1/admin/customers` | CRUD customers | Intwo admin |
| GET/POST/PUT | `/api/v1/admin/customers/{id}/dynamics-config` | Configure D365 env, tenant, legal entity | Intwo admin |
| GET | `/api/v1/admin/customers/{id}/admin-consent-url` | Generate per-tenant admin-consent URL (R5) | Intwo admin |

The admin-consent URL generator returns:
```
https://login.microsoftonline.com/{customerTenantId}/adminconsent
  ?client_id={intwo-pulse-api-app-id}
  &redirect_uri={portal-callback}
```
Send this to the customer's Global Admin during onboarding; on success, flip `AdminConsentGranted = 1`.

> **Cursor AI Prompt — Phase 3**
>
> ```
> Implement authentication and user/admin management for IntwoPulse.Api on .NET 10.
>
> 1. Configure Microsoft.Identity.Web multi-tenant JWT bearer auth (TenantId "organizations", audience api://<API_APP_ID>). Add a custom IssuerValidator that rejects tokens from tenants not present in CustomerDynamicsConfigs.EntraTenantId or the Intwo-admin tenant, using a cached allow-list refreshed every 5 minutes.
> 2. Implement TenantContextMiddleware that sets ITenantContext (CustomerId, tid, oid, IsIntwoAdmin) from validated claims using IgnoreQueryFilters lookups.
> 3. Implement POST /api/v1/me/register (idempotent, creates Pending user) and GET /api/v1/me/profile.
> 4. Implement AccessGuardFilter (IEndpointFilter) enforcing the four gates: Approved, assigned Customer, RequiredFeature flag, active D365 user (via ID365Client.IsUserActiveAsync — stub the D365 call as TODO returning true for now). Add a [RequiredFeature("key")] metadata attribute and an extension .RequireFeature(key).
> 5. Implement all admin endpoints from the table I will paste, gated by an "IntwoAdmin" authorization policy. Include the admin-consent-url generator.
> 6. Add FluentValidation validators for all admin request DTOs. Write audit entries for approve/disable/assign actions.
> 7. Add xUnit tests for: issuer validator rejects unknown tenant; AccessGuard returns 403 at each gate; register is idempotent.
> Use Results.Problem for all error responses (RFC7807). Paste full file contents.
>
> ADMIN ENDPOINTS: <paste the table above>
> ```

---

## Phase 4 — Backend API: Dynamics 365 Integration

### 4.1 On-Behalf-Of token service

The API exchanges the incoming user token for a D365-scoped token, per customer tenant.

```csharp
public sealed class ObOTokenService(
    IConfidentialClientApplicationFactory factory,   // builds MSAL CCA with cert
    ITenantResolver tenants)
    : IObOTokenService
{
    public async Task<string> AcquireForD365Async(string userAssertion, Guid customerId, CancellationToken ct)
    {
        var cfg = await tenants.GetDynamicsConfigAsync(customerId, ct);
        // Build CCA against the CUSTOMER'S tenant authority so OBO resolves their D365.
        var cca = factory.Create(authority:
            $"https://login.microsoftonline.com/{cfg.EntraTenantId}");
        var scope = new[] { $"{cfg.EnvironmentUrl}/.default" }; // D365 F&O resource .default
        var result = await cca.AcquireTokenOnBehalfOf(scope, new UserAssertion(userAssertion))
            .ExecuteAsync(ct);
        return result.AccessToken;
    }
}
```

> **R6/R4 reminders:** the CCA uses the **certificate** credential (from Key Vault). The scope is the customer's D365 resource `.default`. OBO will fail with `invalid_grant` / `AADSTS65001` if that customer's Global Admin hasn't granted admin consent (R5) — catch that and surface a clear onboarding error.

### 4.2 Typed D365 OData client

```csharp
public sealed class D365Client(HttpClient http, IObOTokenService obo, ITenantContext tenant)
    : ID365Client
{
    public async Task<bool> IsUserActiveAsync(User user, CancellationToken ct)
    {
        // Standard data entity: SystemUserEntities / SystemUsers. Filter by email/AAD oid.
        var token = await AcquireAsync(user, ct);
        var url = $"/data/SystemUsers?$filter=Email eq '{user.Email}'&$select=Enable,Email";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new("Bearer", token);
        var resp = await http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode) return false;
        var doc = await resp.Content.ReadFromJsonAsync<ODataList<SystemUserDto>>(ct);
        return doc?.Value.Any(u => u.Enable) == true;
    }
    // ... PR read/write methods below
}
```

Register with resilience (honours D365 priority-based throttling, R9):

```csharp
builder.Services.AddHttpClient<ID365Client, D365Client>()
    .AddStandardResilienceHandler(o =>
    {
        o.Retry.ShouldRetryAfterHeader = true;       // respect Retry-After from D365
        o.Retry.MaxRetryAttempts = 4;
    });
```

### 4.3 Purchase Requisition endpoints

| Method | Route | D365 mapping |
|---|---|---|
| GET | `/api/v1/purchase-requisitions?status=&search=&legalEntity=` | `PurchaseRequisitionHeaders` filtered by `RequisitionerPersonnelNumber`/requester + status |
| GET | `/api/v1/purchase-requisitions/{id}` | header + expanded lines |
| POST | `/api/v1/purchase-requisitions` | create header (Draft) |
| PUT | `/api/v1/purchase-requisitions/{id}` | update header |
| GET | `/api/v1/purchase-requisitions/{id}/lines` | `PurchaseRequisitionLines` by header |
| POST | `/api/v1/purchase-requisitions/{id}/lines` | add line |
| PUT | `/api/v1/purchase-requisitions/{id}/lines/{lineId}` | update line |
| DELETE | `/api/v1/purchase-requisitions/{id}/lines/{lineId}` | delete line |
| POST | `/api/v1/purchase-requisitions/{id}/submit` | **custom X++ service** (R4) |
| POST | `/api/v1/purchase-requisitions/{id}/action` | approve/reject/recall via **custom service** |

**Sample request/response contract (GET detail):**
```jsonc
// 200 OK
{
  "requisitionNumber": "PR-000123",
  "requester": "Pat Fernandes",
  "legalEntity": "USMF",
  "currency": "USD",
  "deliveryDate": "2026-07-01",
  "justification": "Q3 laptop refresh",
  "workflowStatus": "Submitted",
  "totalAmount": 4250.00,
  "notes": "...",
  "lines": [
    { "lineNumber": 1, "category": "Computers", "description": "Surface Laptop 7",
      "quantity": 5, "unit": "ea", "unitPrice": 850.00, "amount": 4250.00,
      "vendor": "1001", "deliveryAddress": "DXB-HQ",
      "financialDimensions": { "CostCenter": "CC100", "Department": "IT" } }
  ]
}
```

### 4.4 The required D365-side custom service (R4)

Standard OData cannot submit to workflow. Publish a thin custom service in the D365 environment (lives in `d365/` in the repo):

```
Service group:  IntwoPulsePRServiceGroup
Service:        IntwoPulsePRService
Operations:
  - submitToWorkflow(requisitionRecId, comment) : { workflowInstanceId, status }
  - takeAction(workflowInstanceId, action, comment)  // action in {Approve, Reject, Recall, Delegate}
```
Internally these call `Workflow::activateFromWorkflowConfigurationName(...)` / the workflow work-item action APIs. The backend calls the custom service via its OData action URL using the OBO token. **Deploy this to every customer environment as part of onboarding** — note it in the runbook.

### 4.5 Metadata caching

Cache low-volatility, read-only reference data **per environment** (procurement categories, units, currencies, vendors-lite) in `IMemoryCache`/Redis with a 30–60 min TTL, keyed `{customerId}:{entity}`. Never cache PR transactional data. This cuts D365 round-trips for picker population on the mobile line screen.

> **Cursor AI Prompt — Phase 4**
>
> ```
> Implement Dynamics 365 F&SCM integration for IntwoPulse.Api on .NET 10.
>
> 1. ObOTokenService: MSAL.NET ConfidentialClientApplication built with the Key Vault certificate, OBO against the CUSTOMER tenant authority resolved from CustomerDynamicsConfig, scope "{EnvironmentUrl}/.default". Cache tokens per (customerId,userOid) until 5 min before expiry. Map AADSTS65001 to a domain error "AdminConsentRequired".
> 2. D365Client (typed HttpClient, BaseAddress = customer EnvironmentUrl) with AddStandardResilienceHandler honoring Retry-After. Implement IsUserActiveAsync (SystemUsers OData), and PR methods: ListHeaders(filters), GetWithLines(id), CreateHeader, UpdateHeader, ListLines, AddLine, UpdateLine, DeleteLine. Map D365 entity fields to clean DTOs (PurchaseRequisitionDto, PurchaseRequisitionLineDto).
> 3. Implement submit + action by calling the custom OData action IntwoPulsePRService.submitToWorkflow / takeAction.
> 4. Metadata cache service (IMemoryCache, 45-min TTL) for categories, units, currencies keyed {customerId}:{entity}.
> 5. Map all PR endpoints from the table I paste, each .RequireFeature("purchase-requisitions") and .AddEndpointFilter<AccessGuardFilter>(). Validate inputs with FluentValidation.
> 6. xUnit tests with a mocked HttpMessageHandler asserting correct OData URLs, $filter encoding, and Retry-After handling.
> Paste full file contents and the endpoint table.
>
> PR ENDPOINTS: <paste the table from 4.3>
> ```

---

## Phase 5 — Web Administration Portal (React + TypeScript)

### 5.1 Stack & structure

Vite + React 19 + TypeScript, `@azure/msal-react` (the SPA path *can* use native MSAL safely — the Expo-Go conflict is mobile-only), `@tanstack/react-query` for server state, and a component library. Use **Fluent UI v9** (`@fluentui/react-components`) — it's the Microsoft design language, fits an enterprise admin tool, and pairs naturally with the Intwo brand tokens.

```
portal/src/
├─ auth/            # msalConfig.ts, AuthProvider.tsx, useAccount.ts
├─ api/             # typed client (generated from OpenAPI), react-query hooks
├─ theme/           # intwoTheme.ts (brand tokens derived from intwo.cloud)
├─ pages/
│  ├─ UsersPage.tsx          # list/filter/approve/disable/assign
│  ├─ CustomersPage.tsx      # CRUD customers
│  ├─ DynamicsConfigPage.tsx # env URL, tenant, legal entity, admin-consent button
│  └─ UserDetailPage.tsx     # legal entities + feature flags
├─ components/
├─ routes.tsx       # React Router; admin-only guard
└─ main.tsx
```

### 5.2 Auth

```ts
// auth/msalConfig.ts
export const msalConfig = {
  auth: {
    clientId: import.meta.env.VITE_PORTAL_CLIENT_ID,
    authority: "https://login.microsoftonline.com/organizations", // multi-tenant
    redirectUri: import.meta.env.VITE_REDIRECT_URI,
  },
  cache: { cacheLocation: "sessionStorage", storeAuthStateInCookie: false },
};
export const apiScopes = [`api://${import.meta.env.VITE_API_APP_ID}/access_as_user`];
```

`react-query` mutations call the backend with the bearer token from `acquireTokenSilent`. The route guard checks the `/me/profile` response for `isIntwoAdmin`.

### 5.3 Branding (derive, don't guess)

Run a one-time extraction of the Intwo brand tokens from intwo.cloud and commit them as `theme/intwoTheme.ts` (primary, secondary, neutral ramp, font family, radius, spacing scale). Build a Fluent UI `BrandVariants` ramp from the primary colour so all components inherit it. **Do not** hardcode hex values across components — everything reads from the token file. (The Cursor prompt below tells Cursor to fetch and derive these.)

### 5.4 Key screens

- **Users:** data grid with status filter (Pending/Approved/Disabled), inline Approve/Disable, row → detail.
- **User detail:** assign customer (dropdown), multiselect legal entities (loaded from the assigned customer's config), feature-flag toggles.
- **Customers:** create/edit; each customer → Dynamics config sub-form.
- **Dynamics config:** environment URL, Entra tenant id, default legal entity, and a prominent **"Generate Admin Consent Link"** button with a copy-to-clipboard + status badge (`AdminConsentGranted`).

> **Cursor AI Prompt — Phase 5**
>
> ```
> Build the Intwo Pulse admin portal: Vite + React 19 + TypeScript + @azure/msal-react + @tanstack/react-query + @fluentui/react-components.
>
> 1. First, fetch https://www.intwo.cloud and derive a brand theme: extract the primary brand color, secondary/accent colors, neutral text colors, font-family, and corner radius. Generate theme/intwoTheme.ts exporting a Fluent UI v9 Theme built from a BrandVariants ramp seeded by the primary color, plus exported tokens. If the site is unreachable, fall back to a documented placeholder palette and leave a TODO.
> 2. auth/: msalConfig.ts (multi-tenant authority "organizations"), AuthProvider wrapping MsalProvider, useAccount hook, acquireToken helper.
> 3. api/: a typed fetch client that injects the bearer token and react-query hooks for: listUsers(statusFilter), approveUser, disableUser, assignCustomer, setLegalEntities, setFeatures, customers CRUD, dynamicsConfig CRUD, getAdminConsentUrl. Base URL from VITE_API_BASE_URL.
> 4. routes.tsx with React Router and an AdminOnly guard reading /me/profile.isIntwoAdmin; redirect non-admins to an "Access denied" page.
> 5. Pages: UsersPage (FluentUI DataGrid + status Dropdown filter + Approve/Disable buttons), UserDetailPage (assign customer, legal-entity multiselect from the customer's config, feature-flag Switches), CustomersPage (DataGrid + create/edit Dialog), DynamicsConfigPage (form + "Generate Admin Consent Link" Button with copy + AdminConsentGranted Badge).
> 6. All colors/fonts/spacing must come from intwoTheme tokens — no inline hex anywhere.
> Provide the full Windows PowerShell setup commands (npm create vite, installs) and full file contents.
> ```

---

## Phase 6 — Mobile Application: Foundation

### 6.1 Initialize & structure (Expo SDK 56)

```
mobile/
├─ app/                      # Expo Router (file-based)
│  ├─ _layout.tsx            # root: AuthProvider + ThemeProvider + nav stack
│  ├─ index.tsx              # Login
│  ├─ (app)/                 # authenticated group
│  │  ├─ _layout.tsx         # guards: redirect to login if no session
│  │  ├─ dashboard.tsx
│  │  └─ pr/
│  │     ├─ index.tsx        # list
│  │     ├─ [id].tsx         # header detail
│  │     └─ [id]/lines.tsx   # lines
├─ src/
│  ├─ auth/                  # IAuthProvider + ExpoAuthSessionProvider + (fallback) MsalProvider
│  ├─ api/                   # typed client + react-query hooks
│  ├─ theme/                 # intwoTheme.ts (brand tokens)
│  └─ components/
├─ app.json                  # Expo config (scheme, plugins)
└─ eas.json                  # build profiles
```

### 6.2 Auth behind an interface (so the MSAL fallback is a one-file swap)

```ts
// src/auth/IAuthProvider.ts
export interface IAuthProvider {
  signIn(): Promise<AuthSession>;
  signOut(): Promise<void>;
  getAccessToken(): Promise<string>; // for api://.../access_as_user, refreshed silently
  getAccount(): AuthAccount | null;
}
```

**Default implementation — `expo-auth-session` (works in Expo Go, R1/R2 avoided):**

```ts
// src/auth/ExpoAuthSessionProvider.ts
import * as AuthSession from "expo-auth-session";
import * as SecureStore from "expo-secure-store";

const discovery = {
  authorizationEndpoint: "https://login.microsoftonline.com/organizations/oauth2/v2.0/authorize",
  tokenEndpoint:        "https://login.microsoftonline.com/organizations/oauth2/v2.0/token",
};
const redirectUri = AuthSession.makeRedirectUri({ scheme: "intwopulse" }); // proxy in Expo Go
const scopes = [`api://${API_APP_ID}/access_as_user`, "openid", "profile", "offline_access"];
// Auth Code + PKCE; tokens persisted in SecureStore; silent refresh via refresh_token.
```

`expo-secure-store` keeps tokens in the iOS Keychain / Android Keystore — never in async-storage or memory only.

> **Migration note (R1):** if a customer's Conditional Access mandates broker-based device compliance, create `MsalAuthProvider` implementing the same `IAuthProvider`, add `react-native-msal` + its config plugin, add a **custom config plugin** that injects a bundle-id-specific `msauth.{bundleId}` iOS URL scheme (avoids the App Store rejection, R2), and switch the provider binding. No screen code changes. This build can no longer run in Expo Go — it requires a development build.

### 6.3 Navigation, theme, API client

- **Navigation:** Expo Router file-based; the `(app)` group's `_layout` redirects to `/` when there's no session.
- **Theme:** same brand-token approach as the portal; `intwoTheme.ts` derived from intwo.cloud, consumed via a `ThemeProvider` and a `useTheme()` hook. No hardcoded colors in screens.
- **API client:** typed `fetch` wrapper that pulls the token from `IAuthProvider.getAccessToken()`, sets `Authorization`, handles 401 (silent refresh then retry) and 403 (surface the backend's clear access message). `react-query` for caching/retries.

> **Cursor AI Prompt — Phase 6**
>
> ```
> Initialize the Intwo Pulse Expo SDK 56 (RN 0.85, TS) mobile app with Expo Router. Windows 11 + OnePlus device target.
>
> 1. Create the app with `npx create-expo-app@latest mobile` and install: expo-auth-session, expo-crypto, expo-secure-store, expo-web-browser, @tanstack/react-query, expo-router.
> 2. Define IAuthProvider (signIn, signOut, getAccessToken, getAccount). Implement ExpoAuthSessionProvider using Authorization Code + PKCE against https://login.microsoftonline.com/organizations, scopes ["api://<API_APP_ID>/access_as_user","openid","profile","offline_access"], redirect via AuthSession.makeRedirectUri({scheme:"intwopulse"}). Persist tokens in expo-secure-store; implement silent refresh using refresh_token; expose getAccessToken that refreshes if <5 min to expiry. Add a STUBBED MsalAuthProvider file with the same interface and a header comment explaining it requires a development build (not Expo Go) and a bundle-specific msauth scheme config plugin.
> 3. Configure app.json: scheme "intwopulse", name/slug, iOS bundleId com.intwo.pulse, Android package com.intwo.pulse.
> 4. Build the typed API client (token injection, 401 silent-refresh-retry, 403 surfaces backend message) + react-query QueryClientProvider.
> 5. theme/: fetch https://www.intwo.cloud and derive intwoTheme.ts (colors, font, radius, spacing); ThemeProvider + useTheme hook; fallback palette with TODO if unreachable.
> 6. Expo Router layout: app/_layout.tsx (providers), app/index.tsx (placeholder Login), app/(app)/_layout.tsx (session guard), dashboard + pr placeholders.
> Provide exact Windows PowerShell commands and full file contents. Ensure everything runs in Expo Go.
> ```

---

## Phase 7 — Mobile Application: UI/UX & Purchase Requisitions

### 7.1 Login screen

- "Sign in with Microsoft" (primary, triggers `IAuthProvider.signIn()`).
- "Register New Account" (same Microsoft sign-in; on first success calls `POST /me/register`, then shows a "Pending approval" state).
- "Contact Administrator" link (mailto / configurable URL).
- Intwo logo + brand gradient background; everything from theme tokens.

### 7.2 Dashboard — built for future modules without refactor

Drive the dashboard from a **declarative module registry** so adding a future module is a data change, not a layout refactor:

```ts
// src/features/moduleRegistry.ts
export const MODULES: ModuleDef[] = [
  { key: "purchase-requisitions", title: "Purchase Requisitions", icon: "doc",
    status: "active", route: "/(app)/pr" },
  { key: "purchase-orders",       title: "Purchase Orders",       status: "coming-soon" },
  { key: "expense-management",    title: "Expense Management",    status: "coming-soon" },
  { key: "workflow-approvals",    title: "Workflow Approvals",    status: "coming-soon" },
  { key: "vendor-approvals",      title: "Vendor Approvals",      status: "coming-soon" },
  { key: "inventory-requests",    title: "Inventory Requests",    status: "coming-soon" },
  { key: "kpi-dashboard",         title: "KPI Dashboard",         status: "coming-soon" },
  { key: "notifications",         title: "Notifications",         status: "coming-soon" },
];
```

The dashboard renders two sections: **Current Features** (active cards, tappable, cross-checked against the user's feature flags from `/me/profile`) and **Future Modules** (disabled cards with a "Coming soon" badge). A new module = one registry entry + its route folder.

### 7.3 Purchase Requisition list

- Bound to `GET /purchase-requisitions` via react-query (pull-to-refresh, infinite scroll).
- Search box (debounced → `search` query param).
- Status filter chips: Draft / Submitted / In Review / Approved / Rejected.
- Row: Requisition #, Description, Company (legal entity), Vendor, Total + Currency, Requested date, **Status pill** (colour-coded from theme).
- Tap → header detail.

### 7.4 PR Header screen (mobile-optimized)

- Read-only when status ≠ Draft; editable fields when Draft.
- Fields: Requisition #, Requester, Legal Entity, Procurement Category, Vendor (picker), Currency (picker), Delivery Date (native date picker), Justification (multiline), Workflow Status (read-only pill), Notes, Total (computed).
- Actions surfaced by status: **Submit** (Draft) → calls `/submit`; **Recall** (Submitted); approve/reject only appear if the user is a workflow approver (the custom service tells you).

### 7.5 PR Lines screen

- List of lines + a sticky "Add line" FAB.
- Per line (bottom-sheet editor, minimal typing): Category (picker from cached metadata), Description, Quantity (numeric pad), Unit (picker), Unit Price (numeric), Amount (auto = qty × price), Vendor (picker), Delivery Address (picker), Financial Dimensions (collapsible). 
- Smart defaults: inherit currency/legal entity/vendor from header; remember last-used category/unit.
- Optimistic updates with react-query; rollback + toast on failure.

### 7.6 Mobile UX principles enforced

Pickers over free text everywhere; numeric keyboards for numeric fields; native date pickers; computed fields are never typed; one primary action per screen; skeleton loaders not spinners; all colours/typography from `intwoTheme`.

> **Cursor AI Prompt — Phase 7**
>
> ```
> Build the Intwo Pulse mobile screens (Expo SDK 56, Expo Router, TS), styled entirely from intwoTheme tokens. Mobile-first: pickers over typing, numeric keyboards, native date pickers, computed fields read-only, skeleton loaders.
>
> 1. app/index.tsx Login: "Sign in with Microsoft" (IAuthProvider.signIn), "Register New Account" (sign in then POST /me/register, then show Pending-approval state), "Contact Administrator" link. Intwo brand gradient + logo.
> 2. src/features/moduleRegistry.ts (paste my MODULES array) and app/(app)/dashboard.tsx rendering "Current Features" (active, tappable, cross-checked vs /me/profile feature flags) and "Future Modules" (disabled cards + "Coming soon" badge). Adding a module must require only a registry entry.
> 3. app/(app)/pr/index.tsx: react-query list from GET /purchase-requisitions, debounced search, status filter chips (Draft/Submitted/In Review/Approved/Rejected), rows showing Req#/Description/LegalEntity/Vendor/Total+Currency/RequestedDate/Status pill, pull-to-refresh, infinite scroll.
> 4. app/(app)/pr/[id].tsx: header detail; editable only when Draft; vendor/currency pickers, native date picker, multiline justification, computed total; status-driven actions (Submit/Recall/Approve/Reject) calling /submit and /action.
> 5. app/(app)/pr/[id]/lines.tsx: line list + Add-line FAB + bottom-sheet editor (category/unit/vendor/address pickers from cached metadata, numeric qty/price, auto amount, collapsible financial dimensions, smart defaults). Optimistic updates with rollback toast.
> 6. Reusable components: StatusPill, PickerField, NumericField, SkeletonList, ModuleCard.
> Provide full file contents. Everything must run in Expo Go.
>
> MODULES: <paste the registry array from 7.2>
> ```

---

## Phase 8 — Testing Strategy

### 8.1 Backend (.NET 10)

- **Unit:** xUnit + `NSubstitute` (or Moq). Cover OBO scope construction, AccessGuard gate logic, issuer validator, DTO mapping. FluentValidation validators tested directly.
- **Integration:** `WebApplicationFactory<Program>` with a real EF Core provider against a **Testcontainers SQL Server** container (closest to Azure SQL). Auth faked via a test `JwtBearer` handler that injects claims. **Mandatory test: `Tenant_A_cannot_read_Tenant_B`** asserting the global query filter (R8). D365 calls intercepted via a fake `HttpMessageHandler`.
- **Contract:** assert the exact OData URLs/`$filter` the D365 client emits, and Retry-After handling (R9).

### 8.2 Mobile (Expo / RN)

- **Unit/component:** Jest + `@testing-library/react-native`. Test the module registry → dashboard rendering, status filter behaviour, computed amount, the 403/401 client handling, and that `IAuthProvider` is consumed (not a concrete provider) so the MSAL swap is safe.
- **Auth:** mock `expo-auth-session`/`expo-secure-store`; assert token refresh fires under the 5-minute threshold.

### 8.3 Portal (React)

- Vitest + Testing Library: AdminOnly guard, approve/disable mutations (mocked), admin-consent URL generation, theme-token usage (no inline hex — lint rule).

### 8.4 E2E

- **API/portal:** Playwright against a deployed dev slot with a seeded test tenant.
- **Mobile:** Maestro flows (Login → Dashboard → PR list → detail → add line → submit) on the OnePlus dev build.

> **Cursor AI Prompt — Phase 8**
>
> ```
> Generate test projects and representative tests for Intwo Pulse.
> 1. .NET: add NSubstitute + Testcontainers.MsSql + Microsoft.AspNetCore.Mvc.Testing to IntwoPulse.Tests. Write: AccessGuardFilter gate tests (403 at each gate), IssuerValidator rejects unknown tenant, ObO scope-building test, a WebApplicationFactory integration test with a fake auth handler and Testcontainers SQL proving Tenant_A_cannot_read_Tenant_B, and a D365Client test using a fake HttpMessageHandler asserting OData $filter URLs and Retry-After retries.
> 2. Mobile: configure Jest + @testing-library/react-native; tests for moduleRegistry→Dashboard, status filter, computed line amount, API client 401-refresh-retry and 403 message, and that screens depend on IAuthProvider. Mock expo-auth-session and expo-secure-store.
> 3. Portal: Vitest + Testing Library tests for AdminOnly guard and admin-consent URL generation.
> 4. Add a Maestro flow file for the mobile happy path.
> Paste full file contents and the Windows PowerShell commands to run each suite.
> ```

---

## Phase 9 — Azure Deployment

Provision with **Bicep** (idempotent, in `infra/`) and deploy via **GitHub Actions**. Below are both the Azure CLI quick-path (for first manual provisioning) and the Bicep/Actions production path. All commands are PowerShell-ready.

### 9.1 Prerequisites
```powershell
az login
az account set --subscription "<sub-id>"
az group create -n rg-intwopulse-prod -l uaenorth   # Dubai-region; pick your nearest
```

### 9.2 Azure SQL
```powershell
az sql server create -g rg-intwopulse-prod -n sql-intwopulse-prod `
  --enable-ad-only-auth --external-admin-name "<aad-group>" --external-admin-sid "<group-object-id>"
az sql db create -g rg-intwopulse-prod -s sql-intwopulse-prod -n IntwoPulse `
  --edition GeneralPurpose --compute-model Serverless --family Gen5 --capacity 2 `
  --auto-pause-delay 60
# Firewall: allow Azure services; for App Service use VNet/Private Endpoint at GA.
az sql server firewall-rule create -g rg-intwopulse-prod -s sql-intwopulse-prod `
  -n AllowAzure --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
```
Use **Entra-only auth** to the DB and grant the App Service's managed identity a contained DB user — no SQL password anywhere.

### 9.3 Key Vault + OBO certificate
```powershell
az keyvault create -g rg-intwopulse-prod -n kv-intwopulse-prod --enable-rbac-authorization true
# Create/import the OBO cert (self-signed for dev; CA-issued for prod):
az keyvault certificate create --vault-name kv-intwopulse-prod -n intwo-obo-cert `
  --policy "$(az keyvault certificate get-default-policy)"
# Upload the cert's PUBLIC key to the API app registration (Certificates & secrets).
```
Store the SQL connection string (Entra-auth form, no password) as secret `Sql--ConnectionString`.

### 9.4 App Service (API)
```powershell
az appservice plan create -g rg-intwopulse-prod -n asp-intwopulse-prod --is-linux --sku P1v3
az webapp create -g rg-intwopulse-prod -p asp-intwopulse-prod -n app-intwopulse-api `
  --runtime "DOTNETCORE:10.0"
az webapp identity assign -g rg-intwopulse-prod -n app-intwopulse-api   # system-assigned MI
# Grant MI access:
az role assignment create --assignee <mi-principal-id> `
  --role "Key Vault Secrets User" --scope <kv-resource-id>
az webapp config appsettings set -g rg-intwopulse-prod -n app-intwopulse-api `
  --settings KeyVault__Uri="https://kv-intwopulse-prod.vault.azure.net/" `
             AzureAd__ClientId="<api-app-id>" AzureAd__TenantId="organizations"
# Deployment slots for safe prod releases:
az webapp deployment slot create -g rg-intwopulse-prod -n app-intwopulse-api -s staging
```

### 9.5 Static Web Apps (portal)
```powershell
az staticwebapp create -g rg-intwopulse-prod -n swa-intwopulse-portal `
  --source https://github.com/<org>/intwo-pulse --branch main `
  --app-location "apps/portal" --output-location "dist" --login-with-github
```

### 9.6 API Management
```powershell
az apim create -g rg-intwopulse-prod -n apim-intwopulse `
  --publisher-email ops@intwo.cloud --publisher-name "Intwo" --sku-name BasicV2
# Import the API from the deployed Swagger:
az apim api import -g rg-intwopulse-prod --service-name apim-intwopulse `
  --path pulse --api-id intwo-pulse-v1 --specification-format OpenApiJson `
  --specification-url "https://app-intwopulse-api.azurewebsites.net/swagger/v1/swagger.json"
```
APIM policies to apply: `validate-jwt` (defence in depth), `rate-limit-by-key` keyed on the `oid` claim, CORS for the portal/mobile origins, and `set-backend-service` to the App Service.

### 9.7 Application Insights + Monitor
```powershell
az monitor app-insights component create -g rg-intwopulse-prod `
  -a appi-intwopulse --location uaenorth --application-type web
# Wire the connection string into the API app settings (APPLICATIONINSIGHTS_CONNECTION_STRING).
```
Create alerts: API 5xx rate, dependency-failure rate to D365, AAD OBO failures (`AdminConsentRequired` spike → onboarding problem), SQL DTU/CPU.

### 9.8 CI/CD — GitHub Actions

Use OIDC federation (no stored cloud secrets). One workflow per app.

```yaml
# .github/workflows/api-ci.yml
name: api-ci
on: { push: { branches: [main], paths: ['apps/api/**'] } }
permissions: { id-token: write, contents: read }
jobs:
  build-test-deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '10.0.x' }
      - run: dotnet test apps/api/IntwoPulse.sln --configuration Release
      - run: dotnet publish apps/api/IntwoPulse.Api -c Release -o ./publish
      - uses: azure/login@v2
        with:
          client-id: ${{ secrets.AZURE_CLIENT_ID }}
          tenant-id: ${{ secrets.AZURE_TENANT_ID }}
          subscription-id: ${{ secrets.AZURE_SUBSCRIPTION_ID }}
      - uses: azure/webapps-deploy@v3
        with: { app-name: app-intwopulse-api, slot-name: staging, package: ./publish }
      # Manual approval gate (GitHub Environment) before swap:
      - run: az webapp deployment slot swap -g rg-intwopulse-prod -n app-intwopulse-api --slot staging
```

Mobile CI uses **EAS**:
```yaml
# .github/workflows/mobile-ci.yml (key steps)
- uses: expo/expo-github-action@v8
  with: { eas-version: latest, token: ${{ secrets.EXPO_TOKEN }} }
- run: eas build --platform android --profile preview --non-interactive   # APK for OnePlus
- run: eas update --branch production --message "${{ github.event.head_commit.message }}"  # OTA JS
```

> **Cursor AI Prompt — Phase 9**
>
> ```
> Generate complete infrastructure-as-code and CI/CD for Intwo Pulse on Azure, Windows-friendly.
> 1. Bicep modules in infra/: sql.bicep (Azure SQL serverless GP, Entra-only auth), keyvault.bicep (RBAC), appservice.bicep (Linux P1v3 plan, DOTNETCORE:10.0 webapp + staging slot + system-assigned MI + Key Vault Secrets User role assignment + app settings), staticwebapp.bicep, apim.bicep (BasicV2 + validate-jwt + rate-limit-by-key on oid + CORS policy), monitoring.bicep (App Insights + alert rules for 5xx, D365 dependency failures, AAD OBO failures, SQL CPU). main.bicep composes them with parameters for env (dev/staging/prod) and region uaenorth.
> 2. A what-if PR workflow and an apply-on-main workflow for infra.
> 3. api-ci.yml (build/test/publish/deploy to staging slot, GitHub Environment approval gate, slot swap) using azure/login OIDC.
> 4. portal-ci.yml deploying apps/portal to Static Web Apps.
> 5. mobile-ci.yml using expo/expo-github-action: eas build android preview profile (APK) and eas update OTA.
> 6. eas.json with development (dev client), preview (APK), and production (store) profiles.
> Paste full file contents and the Windows PowerShell az commands to bootstrap the OIDC federated credential and resource group.
> ```

---

## Phase 10 — Security Hardening & Production Readiness

### 10.1 Security checklist
- [ ] Multi-tenant **issuer validator** rejects un-onboarded tenants (not just signature/audience). *(top risk)*
- [ ] OBO uses a **certificate** (Key Vault), not a client secret; secret never in source/config/logs.
- [ ] App Service → Key Vault and → SQL via **Managed Identity**; zero stored credentials.
- [ ] Tenant isolation enforced by EF **global query filter**; `CustomerId` sourced only from validated claims; covered by the `Tenant_A_cannot_read_Tenant_B` test.
- [ ] All inputs validated (FluentValidation); EF Core parameterizes queries (no string-concatenated SQL); OData `$filter` values URL-encoded/escaped to prevent injection into D365 queries.
- [ ] HTTPS-only + HSTS; TLS 1.2+; APIM `validate-jwt` as defence-in-depth.
- [ ] CORS locked to known portal/mobile origins; no `*`.
- [ ] Tokens on device in **SecureStore** (Keychain/Keystore), never AsyncStorage; short-lived access tokens + refresh.
- [ ] PII minimised in DB (identifiers + email only); audit log captures admin actions; logs scrubbed of tokens.
- [ ] Dependency scanning (Dependabot) + SAST (CodeQL) in CI; `dotnet list package --vulnerable` gate.
- [ ] Rate limiting at APIM keyed on `oid`; backend secondary limiter.

### 10.2 Performance checklist
- [ ] EF Core `EnableRetryOnFailure`; `AsNoTracking` for reads; projection to DTOs (no over-fetch).
- [ ] Indexes on `Users.CustomerId`, `CustomerDynamicsConfigs.CustomerId`, `AuditEvents(CustomerId,CreatedUtc)`.
- [ ] D365 metadata cached (45-min TTL); HttpClient pooling via `IHttpClientFactory`; resilience handler honours Retry-After.
- [ ] OBO tokens cached per (customer,user) until ~5 min pre-expiry.
- [ ] Mobile: react-query caching, optimistic updates, skeletons; Hermes v1 (SDK 56) for fast cold start.

### 10.3 Scalability checklist
- [ ] App Service P1v3 with autoscale (CPU > 70% → scale out); revisit Container Apps only if event-scaling needed.
- [ ] Azure SQL serverless auto-scale; monitor for sustained load → move to provisioned vCores; per-tenant DB path documented for isolation-demanding customers.
- [ ] APIM Basic v2 → Standard/Premium as external traffic grows.
- [ ] Stateless API (no in-proc session) so scale-out is safe; distributed cache (Redis) when you outgrow in-memory metadata cache.

### 10.4 App Store / Play Store prep
- [ ] `eas.json` production profile; bump iOS `buildNumber` / Android `versionCode` per release.
- [ ] App signing: iOS via EAS-managed credentials or App Store Connect API key; Android via Play App Signing (EAS-managed keystore).
- [ ] Privacy policy URL + data-safety form (you collect email + identifiers + auth tokens; declare no sale of data).
- [ ] Screenshots per device class; app icon & splash from brand tokens; store listing copy.
- [ ] If you stay on `expo-auth-session`, **no `msauth` scheme issue**. If you switch to `react-native-msal`, add the bundle-specific `msauth.{bundleId}` scheme via config plugin **before** `eas submit` (R2).
- [ ] EAS Update (OTA) channels mapped to release branches; runtime version bumped only on native changes.

### 10.5 AppSource publication readiness
- [ ] Multi-tenant app registration **verified publisher**; publisher domain verified.
- [ ] App registration requests **only** the permissions it needs (`access_as_user`, Dynamics ERP `user_impersonation`); justify each.
- [ ] Admin-consent flow documented for customers (the per-tenant consent URL from Phase 3); onboarding runbook in `docs/`.
- [ ] Transactability / lead-gen offer configured in Partner Center; meet AppSource technical + marketing validation; SOC2/ISO posture noted if available.
- [ ] The D365 custom workflow service packaged as a deployable model/extension with install instructions (it's a prerequisite in each customer environment).

> **Cursor AI Prompt — Phase 10**
>
> ```
> Harden Intwo Pulse for production.
> 1. Backend: add a SecurityHeaders middleware (HSTS, X-Content-Type-Options, Referrer-Policy, CSP for swagger), tighten CORS to configured origins, add a per-oid rate limiter (System.Threading.RateLimiting), add a log scrubber that redacts bearer tokens, and add `dotnet list package --vulnerable` + CodeQL to CI. Add the missing EF indexes as a migration and switch read queries to AsNoTracking with DTO projection.
> 2. Produce appsettings.Production.json with all secrets referenced via Key Vault (no literal secrets) and Production logging levels.
> 3. Mobile: finalize eas.json (development/preview/production), and write a custom Expo config plugin `with-msauth-scheme` that injects an iOS msauth.{bundleId} URL scheme during prebuild (for the future react-native-msal path) — include it commented-out in app.json with usage notes.
> 4. Generate docs/onboarding-runbook.md covering: create customer + Dynamics config, send per-tenant admin-consent URL, deploy the IntwoPulsePRService custom service to the customer environment, verify the user exists in D365 SystemUsers, approve+assign+enable feature in the portal.
> 5. Generate docs/security-checklist.md and docs/appsource-readiness.md from the checklists I provide.
> Paste full file contents.
> ```

---

## Appendix A — Onboarding a new customer (zero code change)

1. Portal → Customers → **Create** (name).
2. Portal → Dynamics Config → set **Environment URL**, **Entra tenant id**, **default legal entity**.
3. Portal → **Generate Admin Consent Link** → send to the customer's Global Admin → they consent → `AdminConsentGranted` flips to ✓.
4. Deploy the **IntwoPulsePRService** custom service to that customer's D365 environment.
5. Ensure the end users exist and are **enabled** in that environment (D365 `SystemUsers`).
6. As users sign in, they appear as **Pending** → Approve, **Assign to customer**, set **legal entities**, enable the **purchase-requisitions** feature.
7. Users now pass all four access gates and can transact.

## Appendix B — Build order for the team

Phase 1 (scaffold) → 2 (API foundation + DB) → 3 (auth + admin) → 5 (portal, so you can administer) → 4 (D365 integration) + D365 custom service → 6 (mobile foundation) → 7 (mobile PR) → 8 (tests throughout) → 9 (deploy) → 10 (harden). Portal precedes mobile deliberately: you need to approve/assign users before a mobile user can pass the access gates end-to-end.
