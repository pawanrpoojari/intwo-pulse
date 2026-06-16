-- =====================================================================
-- Intwo Pulse — Database Schema (Azure SQL)
-- Source of truth: Docs/Intwo-Pulse-Implementation-Playbook.md (Phase 1.3)
--
-- Design: SINGLE database, SHARED schema, tenant discriminator (CustomerId).
-- Isolation is enforced at the ORM layer by EF Core GLOBAL QUERY FILTERS on
-- CustomerId, where CustomerId comes ONLY from the validated token.
--
-- IMPORTANT: Purchase Requisition data is NOT stored here. D365 is the system
-- of record; the app reads/writes PRs live against D365 through the backend.
-- This database stores only tenancy, identity, entitlements, and audit.
-- (Optionally, short-TTL read-only D365 reference metadata may be cached, but
--  not in these tables.)
-- =====================================================================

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
