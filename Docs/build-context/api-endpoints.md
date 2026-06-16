# Intwo Pulse — API Endpoints Reference

Source of truth: `Docs/Intwo-Pulse-Implementation-Playbook.md` (Phases 3 and 4).

All endpoints are served by the **Intwo Pulse API** (.NET 10 Minimal API) and
versioned via URL segment: `/api/v1/...`. Tokens are validated for issuer,
audience (`api://<api-app-id>`), signature, and expiry. The tenant context
(`CustomerId`) is taken **only** from the validated token.

Every data-serving endpoint runs through the **four-gate `AccessGuardFilter`**
(Approved + assigned Customer + feature enabled + active D365 user). Admin
endpoints are gated by the **`IntwoAdmin`** authorization policy instead.

---

## Health

| Method | Route | Purpose |
|---|---|---|
| GET | `/health/live` | Liveness probe. |
| GET | `/health/ready` | Readiness probe (includes DbContext + Key Vault checks). |
| GET | `/health/startup` | Startup probe. |

---

## Identity / "me" (any authenticated user)

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/me/register` | Called once after first Microsoft sign-in. Creates a **Pending** user from validated token claims. **Idempotent** (returns the existing profile if already registered). |
| GET | `/api/v1/me/profile` | Returns the caller's profile, including `isIntwoAdmin`, status, assigned customer, and enabled feature flags. Used by clients to drive UI/route guards. |

---

## Admin (requires `IntwoAdmin` policy)

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/v1/admin/users` | List registered users (filter by status: Pending/Approved/Disabled/Rejected). |
| POST | `/api/v1/admin/users/{id}/approve` | Approve a user. Writes an audit entry. |
| POST | `/api/v1/admin/users/{id}/disable` | Disable a user. Writes an audit entry. |
| POST | `/api/v1/admin/users/{id}/assign-customer` | Assign a user to a customer. Writes an audit entry. |
| PUT | `/api/v1/admin/users/{id}/legal-entities` | Set the legal entities the user is entitled to. |
| PUT | `/api/v1/admin/users/{id}/features` | Toggle the user's feature flags (e.g. `purchase-requisitions`). |
| GET / POST / PUT | `/api/v1/admin/customers` | Create / read / update customers. |
| GET / POST / PUT | `/api/v1/admin/customers/{id}/dynamics-config` | Configure a customer's D365 environment URL, Entra tenant id, and default legal entity. |
| GET | `/api/v1/admin/customers/{id}/admin-consent-url` | Generate the per-tenant **admin-consent URL** to send to the customer's Global Admin during onboarding. On success, `AdminConsentGranted` is flipped to true. |

**Admin-consent URL shape:**

```
https://login.microsoftonline.com/{customerTenantId}/adminconsent
  ?client_id={intwo-pulse-api-app-id}
  &redirect_uri={portal-callback}
```

---

## Purchase Requisitions (requires feature `purchase-requisitions` + four gates)

Data is read/written **live against D365** through the backend; D365 is the
system of record. Workflow transitions go through a **custom X++ service**, not
plain OData (see note below).

| Method | Route | D365 mapping / purpose |
|---|---|---|
| GET | `/api/v1/purchase-requisitions?status=&search=&legalEntity=` | List `PurchaseRequisitionHeaders` filtered by requester + status. |
| GET | `/api/v1/purchase-requisitions/{id}` | Header + expanded lines. |
| POST | `/api/v1/purchase-requisitions` | Create header (Draft). |
| PUT | `/api/v1/purchase-requisitions/{id}` | Update header. |
| GET | `/api/v1/purchase-requisitions/{id}/lines` | List `PurchaseRequisitionLines` for the header. |
| POST | `/api/v1/purchase-requisitions/{id}/lines` | Add a line. |
| PUT | `/api/v1/purchase-requisitions/{id}/lines/{lineId}` | Update a line. |
| DELETE | `/api/v1/purchase-requisitions/{id}/lines/{lineId}` | Delete a line. |
| POST | `/api/v1/purchase-requisitions/{id}/submit` | Submit to workflow via the **custom X++ service** `IntwoPulsePRService.submitToWorkflow`. |
| POST | `/api/v1/purchase-requisitions/{id}/action` | Approve / Reject / Recall / Delegate via the **custom service** `IntwoPulsePRService.takeAction`. |

> **Why the custom service?** Standard D365 OData lets you read/write PR fields
> but **cannot transition workflow state** (Submit/Approve/Reject/Recall).
> Those actions must call the custom service group `IntwoPulsePRServiceGroup` /
> service `IntwoPulsePRService`, deployed to every customer environment as part
> of onboarding.

---

## Cross-cutting behaviour

- **Errors** use RFC 7807 `ProblemDetails` with a correlation id; internal
  detail is logged to App Insights, never leaked to the client.
- **Resilience:** the D365 HttpClient honours `Retry-After` (priority-based
  throttling) with retry.
- **OBO failures:** `AADSTS65001` (admin consent not granted) is mapped to a
  clear `AdminConsentRequired` onboarding error.
- **Rate limiting:** enforced at APIM keyed on the `oid` claim, with a secondary
  limiter in the backend.
