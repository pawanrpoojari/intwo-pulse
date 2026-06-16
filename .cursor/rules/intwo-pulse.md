---
description: Standing rules for the Intwo Pulse project. Apply to every task in this repository.
alwaysApply: true
---

# Intwo Pulse — Standing Project Rules

These rules are non-negotiable for the entire project. They are derived from
`Docs/Intwo-Pulse-Implementation-Playbook.md`. Read that playbook whenever you
need full detail; this file is the always-on summary you must obey.

Intwo Pulse is a **commercial, multi-tenant SaaS** that extends Microsoft
Dynamics 365 Finance & Supply Chain Management (D365 F&SCM) into a mobile app,
starting with **Purchase Requisitions**.

---

## 1. Non-negotiable technology versions

Do not substitute, downgrade, or "modernize" these without an explicit
instruction from the project owner.

| Layer | Technology | Why it is fixed |
|---|---|---|
| Backend runtime | **.NET 10 (LTS)** | .NET 9 is Standard-Term Support and reaches end-of-life Nov 2026. A commercial SaaS must run on an LTS runtime (supported to Nov 2028). Never target .NET 9 or .NET 8. |
| ORM | **EF Core 10** | Matches the .NET 10 LTS line. |
| Mobile | **Expo SDK 56** (React Native 0.85, React 19.2) | Current SDK with New Architecture + Hermes v1 as defaults. |
| Mobile login | **`expo-auth-session`** (Authorization Code + PKCE) | See the hard rule below. **NEVER use `react-native-msal` as the default.** |
| Admin portal | **React + Vite + TypeScript** (with `@azure/msal-react`) | SPA hosted on Azure Static Web Apps. |
| Database | **Azure SQL** | Single database, shared schema, `CustomerId` discriminator. |
| API hosting | **Azure App Service (Linux)** | Container Apps is documented only as a future scale path. |
| Secrets | **Azure Key Vault** | Read via Managed Identity. No secrets in source, config, or logs. |

### Mobile login: why NOT `react-native-msal`

`react-native-msal` ships a **native module**. Native modules **cannot run in
Expo Go** — the moment it is added, Expo Go stops working and a custom
development build is required. It also triggers a known **iOS App Store
rejection** over the generic `msauth` URL scheme.

The mobile app never talks to Dynamics directly, so it only needs a standard
OAuth2 public-client login (auth-code + PKCE) for **our own API**.
`expo-auth-session` does this cleanly, **works in Expo Go**, and uses the
system browser (so it honours each customer's Conditional Access / SSO).

Keep `react-native-msal` only as a **documented fallback** behind an
`IAuthProvider` interface, for the single case where a customer's Conditional
Access requires broker-based device compliance. Switching providers must remain
a one-file change.

---

## 2. Security model (must hold for every feature)

- **Front-door auth only gets a token for OUR API.** The mobile app and the
  admin portal authenticate the user against their home tenant (multi-tenant
  endpoint `/organizations`) and receive an access token whose audience is the
  **Intwo Pulse API** — and nothing else.
- **The API performs the On-Behalf-Of (OBO) exchange** to reach each customer's
  Dynamics 365 environment. The backend is the confidential client.
- **No Dynamics tokens ever reach the device.** Devices and the SPA never hold
  D365 permissions or D365 tokens.
- **Secrets come from Key Vault via Managed Identity.** The OBO **certificate**
  (not a client secret) and the SQL connection string live in Key Vault; the App
  Service reads them with its system-assigned managed identity. Never put a
  secret in `appsettings`, source, or logs.
- **Validate the issuer, not just the signature.** Because the API is
  multi-tenant (`TenantId = organizations`), a token signed by Microsoft from an
  un-onboarded tenant must still be **rejected at the issuer stage**. Only accept
  tenants present in `CustomerDynamicsConfigs.EntraTenantId` or the Intwo-admin
  tenant.

---

## 3. The four-gate access rule

Every data-serving request must pass **all four gates** (enforced by the
`AccessGuardFilter` endpoint filter) before any customer data is returned:

1. **Approved** — the user's status in the Intwo database is `Approved`.
2. **Assigned Customer** — the user has a non-null `CustomerId`.
3. **Feature enabled** — the route's required feature flag (e.g.
   `purchase-requisitions`) is enabled for that user.
4. **Active D365 user** — the user is active in that customer's Dynamics 365
   environment (checked against `SystemUsers`).

Any failed gate returns a clear `403` with a plain-language reason. Never skip a
gate "for now" on a data endpoint.

---

## 4. Multi-tenant isolation rule

- The database is **one shared schema** distinguished by `CustomerId`.
- **Every query is filtered by `CustomerId`** using EF Core **global query
  filters**.
- The `CustomerId` (tenant context) is sourced **only from the validated token**
  — never from a request body, header, query string, or route parameter.
- Only Intwo admins bypass the filter (they manage all tenants).
- The isolation guarantee is protected by the mandatory integration test
  `Tenant_A_cannot_read_Tenant_B`.

---

## 5. Working-style rules (the project owner is NOT a software developer)

Treat every interaction as if explaining to a smart non-programmer.

- **Explain in plain language.** After every action, say in non-technical terms
  *what* you did and *why* it matters. Avoid jargon; when a technical term is
  unavoidable, define it briefly (see `docs/build-context/glossary.md`).
- **Always give exact Windows PowerShell commands** and say **where to paste
  them** (e.g. "paste this into the PowerShell terminal at the bottom of
  Cursor"). Commands must be PowerShell-correct (this machine is Windows 11 +
  PowerShell — `ls -la` and other bash-isms do not work).
- **Do ONE logical step at a time.** Before any large or hard-to-undo change
  (installing tooling, creating many files, deleting, deploying), **stop and ask
  for confirmation** and explain the impact first.
- **Never invent file paths, commands, resource names, or API shapes.** If
  something is unknown, check the playbook or the files in
  `docs/build-context/`, or ask. Do not guess.
- **Never skip error handling.** Generated code must handle failures explicitly
  (validation, try/catch where appropriate, clear error responses). No silent
  failures, no "happy path only" code.
- **Cite the source of truth.** When a decision comes from the playbook, say so,
  so the owner can verify it.

---

## 6. Reference material

When you need detail, consult these (do not re-derive them):

- `Docs/Intwo-Pulse-Implementation-Playbook.md` — the full architecture spec.
- `docs/build-context/schema.sql` — the database schema.
- `docs/build-context/api-endpoints.md` — every API endpoint and its purpose.
- `docs/build-context/glossary.md` — plain-language definitions of key terms.
