# Intwo Pulse — Azure deployment (Phase 9)

This folder contains **Bicep** templates and helper scripts to deploy Intwo Pulse to Azure, as defined in `Docs/Intwo-Pulse-Implementation-Playbook.md` Phase 9.

## What gets created

| Resource | Name pattern | Purpose |
|---|---|---|
| Log Analytics + App Insights | `log-intwopulse-{env}`, `appi-intwopulse-{env}` | Monitoring and API telemetry |
| Key Vault | `kv-intwopulse-{env}` | OBO certificate (PFX secret) + SQL connection string |
| Azure SQL | `sql-intwopulse-{env}` / `IntwoPulse` | Identity & tenancy database (serverless GP) |
| App Service (Linux) | `app-intwopulse-api-{env}` | .NET 10 API with system-assigned managed identity |
| Static Web App | `swa-intwopulse-portal-{env}` | React admin portal |
| API Management *(optional)* | `apim-intwopulse-{env}` | External API gateway — **defer until GA** if budget is tight |

## Files

```
infra/
  main.bicep                 # Composes all modules
  parameters/dev.bicepparam  # Dev sizing (B1 App Service, no APIM)
  parameters/prod.bicepparam # Prod sizing (P1v3 + staging slot)
  modules/                   # Individual resource templates
  scripts/
    bootstrap-github-oidc.ps1
    create-obo-certificate.ps1
    store-sql-connection.ps1
```

## OBO certificate (plain-language summary)

The API proves its identity to Microsoft using a **certificate** (not a password):

1. **`create-obo-certificate.ps1`** creates a certificate, stores the **private** part in Key Vault secret `intwo-obo-cert` (PFX as base64 — what the API reads).
2. You upload the **public** `.cer` file to the **Intwo Pulse API** app registration in Entra (Certificates & secrets).

Both steps are required. Key Vault alone is not enough — Entra must trust the public certificate.

## API Management (optional)

Set `deployApim = true` in your parameter file only when you need external exposure, AppSource-style throttling, or a stable public URL in front of the App Service. **BasicV2 has a meaningful monthly cost.** Until then, clients call the App Service URL directly; the API already enforces access gates and rate limiting internally.

## GitHub Actions

| Workflow | Trigger | Does |
|---|---|---|
| `infra-what-if.yml` | PR touching `infra/` | Preview infrastructure changes |
| `infra-deploy.yml` | Push to `main` (infra) | Apply Bicep |
| `api-ci.yml` | Push to `main` (API) | Test, publish, deploy App Service |
| `portal-ci.yml` | Push to `main` (portal) | Build Vite app, deploy Static Web App |

See the numbered checklist in the conversation / your team's runbook for secret names and bootstrap order.

## Local validation

```powershell
az bicep build --file infra/main.bicep
az deployment group what-if `
  --resource-group rg-intwopulse-dev `
  --template-file infra/main.bicep `
  --parameters infra/parameters/dev.bicepparam
```
