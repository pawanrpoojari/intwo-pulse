# Intwo Pulse Admin Portal

React + Vite + TypeScript admin portal for Intwo Pulse (Phase 5).

## Stack

- **React 19** + **Vite** + **TypeScript**
- **@azure/msal-react** — Microsoft multi-tenant sign-in
- **@tanstack/react-query** — server state
- **@fluentui/react-components** — UI (theme tokens in `src/theme/`)

## Local setup (Windows PowerShell)

**Prerequisites:** Node.js 20+ ([https://nodejs.org](https://nodejs.org)). Restart PowerShell after installing.

Paste these commands into PowerShell:

```powershell
cd c:\Scripts\intwo-pulse\apps\portal
npm install
npm run dev
```

Open **http://localhost:5173** in your browser.

Also ensure the API is running on **http://localhost:5140**:

```powershell
cd c:\Scripts\intwo-pulse\apps\api\IntwoPulse.Api
dotnet run
```

## Environment

Copy `.env.example` to `.env` (already done for local dev). Values match `appsettings.Development.json`:

| Variable | Purpose |
|---|---|
| `VITE_PORTAL_CLIENT_ID` | Entra app registration for the portal SPA |
| `VITE_API_APP_ID` | Intwo Pulse API app id (token audience) |
| `VITE_API_BASE_URL` | Local API base URL |
| `VITE_REDIRECT_URI` | Portal redirect URI (`http://localhost:5173`) |

## Entra redirect URI

In the Azure Portal, on the **Portal** app registration (`6633f8c7-…`), add a **Single-page application** redirect URI:

```
http://localhost:5173
```

## Make yourself an Intwo admin

1. Sign in once at http://localhost:5173 (creates your user via `POST /me/register`).
2. Run this in **SQL Server Management Studio** against `IntwoPulse` (replace the email):

```sql
UPDATE Users
SET IsIntwoAdmin = 1,
    Status = 1,
    ApprovedUtc = SYSUTCDATETIME()
WHERE Email = N'your-email@yourdomain.com';
```

3. Refresh the portal and open **Admin console** or go to `/admin/users`.

## Screens

- **Home** — corporate landing + sign-in
- **Users** — list, filter, approve/disable, open detail
- **User detail** — assign customer, legal entities, purchase-requisitions flag
- **Customers** — create/edit
- **Dynamics config** — environment URL, tenant id, legal entity, admin consent link

Non-admins see **Access denied** after sign-in.
