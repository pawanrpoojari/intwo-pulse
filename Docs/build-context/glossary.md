# Intwo Pulse — Plain-Language Glossary

These definitions are written for a non-developer. They explain the key terms
used throughout `Docs/Intwo-Pulse-Implementation-Playbook.md`.

---

## OBO (On-Behalf-Of)

A secure way for our server to act "on behalf of" a signed-in user when it
talks to another system.

Think of it like a hotel concierge. You (the user) hand the concierge (our API)
a request. You do **not** give the concierge the keys to every room. Instead the
concierge uses their own trusted credentials to fetch what you asked for, in
your name. In Intwo Pulse, the phone app gives our API a token that only works
for *our* API. Our API then does the OBO exchange to get a separate token that
works for the customer's Dynamics 365 — so the phone never holds Dynamics keys.

---

## Multi-tenant

"Tenant" means one customer organization. **Multi-tenant** means one single
running system serves many separate customers at once, while keeping each
customer's data completely walled off from the others.

Like an apartment building: one building (our app), many private apartments
(customers). Everyone shares the plumbing and front door, but no one can walk
into another tenant's apartment. In Intwo Pulse, every database record carries a
`CustomerId`, and every query is automatically filtered to the signed-in user's
own customer.

---

## Legal entity

A legally registered company within a customer's Dynamics 365 setup. A single
customer (e.g. a corporate group) often runs **several** legal entities — for
example one per country or per subsidiary — each with its own books, currency,
and approvals.

In Dynamics this is identified by a short code (the `DataAreaId`, e.g. `USMF`).
A user in Intwo Pulse can be entitled to one or more legal entities, and a
purchase requisition always belongs to a specific legal entity.

---

## Requisition (Purchase Requisition, "PR")

An internal request to buy something — it says *what* is needed, *how much*,
and *why* — submitted for approval **before** an actual purchase order is sent
to a vendor.

Example: an employee needs five laptops, so they raise a purchase requisition;
it goes through an approval workflow; once approved it can become a purchase
order. Purchase Requisitions are the first feature Intwo Pulse delivers, and the
requisition data lives in Dynamics 365 (not in our own database).

---

## App Service (Azure App Service)

A Microsoft Azure service that **hosts and runs our web/API application** for us,
without us having to manage the underlying servers, operating system, or
patching. We hand it our compiled application and it keeps it running, scales it
when busy, and handles HTTPS.

In Intwo Pulse, the .NET 10 backend API runs on Azure App Service (Linux).

---

## Key Vault (Azure Key Vault)

A locked, audited safe in Azure for **secrets** — passwords, certificates, and
connection strings — so they are never written into the app's code or config
files.

In Intwo Pulse, the certificate used for the OBO exchange and the database
connection string live in Key Vault. The App Service is given a **Managed
Identity** (a built-in, password-free identity) that is allowed to read those
secrets at runtime. This means no human ever copies a secret into the code, and
there is nothing sensitive sitting in the source repository.
