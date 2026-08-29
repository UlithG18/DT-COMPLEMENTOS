-- ============================================================
-- PQRS Platform - Database Initialization Script
-- Database First approach - run on first container startup
-- ============================================================

-- Enable pgvector extension
CREATE EXTENSION IF NOT EXISTS vector;

-- ============================================================
-- ENUMS
-- ============================================================

DO $$ BEGIN
    CREATE TYPE user_role AS ENUM ('Admin', 'Agent');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    ALTER TYPE user_role ADD VALUE 'SuperAdmin';
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE ticket_type AS ENUM ('Question', 'Complaint', 'Claim', 'Suggestion', 'Other');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE ticket_priority AS ENUM ('Low', 'Medium', 'High', 'Critical');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE ticket_status AS ENUM ('Open', 'InProgress', 'Resolved', 'Escalated');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE sentiment_type AS ENUM ('Positive', 'Neutral', 'Negative');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

-- ============================================================
-- TABLES
-- ============================================================

CREATE TABLE IF NOT EXISTS "Tenants" (
    "Id"              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "Name"            VARCHAR(200) NOT NULL,
    "Slug"            VARCHAR(200) NOT NULL,
    "ApiKey"          VARCHAR(200) NOT NULL,
    "AllowedDomains"  TEXT[] NOT NULL DEFAULT '{}',
    "IsActive"        BOOLEAN NOT NULL DEFAULT TRUE,
    "CreatedAt"       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE "Tenants" ADD COLUMN IF NOT EXISTS "AllowedDomains" TEXT[] NOT NULL DEFAULT '{}';

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Tenants_Slug" ON "Tenants" ("Slug");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Tenants_ApiKey" ON "Tenants" ("ApiKey");

-- ============================================================

CREATE TABLE IF NOT EXISTS "Users" (
    "Id"            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TenantId"      UUID NOT NULL REFERENCES "Tenants"("Id") ON DELETE CASCADE,
    "Email"         VARCHAR(300) NOT NULL,
    "PasswordHash"  TEXT NOT NULL,
    "FullName"      VARCHAR(300) NOT NULL,
    "Role"          user_role NOT NULL DEFAULT 'Agent',
    "IsActive"      BOOLEAN NOT NULL DEFAULT TRUE,
    "CreatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS "IX_Users_TenantId_Id" ON "Users" ("TenantId", "Id");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_TenantId_Email" ON "Users" ("TenantId", "Email");

-- ============================================================

CREATE TABLE IF NOT EXISTS "Tickets" (
    "Id"            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TenantId"      UUID NOT NULL REFERENCES "Tenants"("Id") ON DELETE CASCADE,
    "Title"         VARCHAR(500) NOT NULL,
    "Description"   TEXT NOT NULL,
    "Type"          ticket_type NOT NULL DEFAULT 'Other',
    "Priority"      ticket_priority NOT NULL DEFAULT 'Medium',
    "Status"        ticket_status NOT NULL DEFAULT 'Open',
    "Sentiment"     sentiment_type NOT NULL DEFAULT 'Neutral',
    "Summary"       VARCHAR(2000) NOT NULL DEFAULT '',
    "CustomerName"  VARCHAR(300) NOT NULL DEFAULT '',
    "CustomerEmail" VARCHAR(300) NOT NULL DEFAULT '',
    "ResolvedByRag" BOOLEAN NOT NULL DEFAULT FALSE,
    "SubmittedBy"   VARCHAR(300) NOT NULL DEFAULT '',
    "AgentId"       UUID REFERENCES "Users"("Id") ON DELETE SET NULL,
    "CreatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "UpdatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE "Tickets" ADD COLUMN IF NOT EXISTS "CustomerName" VARCHAR(300) NOT NULL DEFAULT '';
ALTER TABLE "Tickets" ADD COLUMN IF NOT EXISTS "CustomerEmail" VARCHAR(300) NOT NULL DEFAULT '';
ALTER TABLE "Tickets" ADD COLUMN IF NOT EXISTS "ResolvedByRag" BOOLEAN NOT NULL DEFAULT FALSE;

CREATE INDEX IF NOT EXISTS "IX_Tickets_TenantId_Id" ON "Tickets" ("TenantId", "Id");
CREATE INDEX IF NOT EXISTS "IX_Tickets_TenantId_Status" ON "Tickets" ("TenantId", "Status");
CREATE INDEX IF NOT EXISTS "IX_Tickets_TenantId_Priority" ON "Tickets" ("TenantId", "Priority");

-- ============================================================

CREATE TABLE IF NOT EXISTS "KnowledgeArticles" (
    "Id"          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TenantId"    UUID NOT NULL REFERENCES "Tenants"("Id") ON DELETE CASCADE,
    "Title"       VARCHAR(500) NOT NULL,
    "Content"     TEXT NOT NULL,
    "Category"    VARCHAR(200) NOT NULL,
    "Embedding"   vector(1536),
    "CreatedAt"   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "UpdatedAt"   TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS "IX_KnowledgeArticles_TenantId_Id" ON "KnowledgeArticles" ("TenantId", "Id");
CREATE INDEX IF NOT EXISTS "IX_KnowledgeArticles_TenantId_Category" ON "KnowledgeArticles" ("TenantId", "Category");

-- HNSW index for vector similarity search (cosine distance)
CREATE INDEX IF NOT EXISTS "IX_KnowledgeArticles_Embedding_HNSW"
    ON "KnowledgeArticles"
    USING hnsw ("Embedding" vector_cosine_ops)
    WITH (m = 16, ef_construction = 64);

-- ============================================================

CREATE TABLE IF NOT EXISTS "TicketResponses" (
    "Id"            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TicketId"      UUID NOT NULL REFERENCES "Tickets"("Id") ON DELETE CASCADE,
    "TenantId"      UUID NOT NULL,
    "Message"       TEXT NOT NULL,
    "AuthorId"      UUID REFERENCES "Users"("Id") ON DELETE SET NULL,
    "IsFromAgent"   BOOLEAN NOT NULL DEFAULT FALSE,
    "CreatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS "IX_TicketResponses_TenantId_Id" ON "TicketResponses" ("TenantId", "Id");
CREATE INDEX IF NOT EXISTS "IX_TicketResponses_TicketId_TenantId" ON "TicketResponses" ("TicketId", "TenantId");

-- ============================================================

CREATE TABLE IF NOT EXISTS "TicketDeflections" (
    "Id"            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TenantId"      UUID NOT NULL REFERENCES "Tenants"("Id") ON DELETE CASCADE,
    "Message"       VARCHAR(2000) NOT NULL DEFAULT '',
    "CreatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS "IX_TicketDeflections_TenantId_Id" ON "TicketDeflections" ("TenantId", "Id");

-- ============================================================
-- SEED DATA (default tenant for development)
-- ============================================================

INSERT INTO "Tenants" ("Id", "Name", "Slug", "ApiKey", "AllowedDomains", "IsActive", "CreatedAt")
VALUES (
    'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11',
    'Demo Tenant',
    'demo',
    'demo-api-key-12345',
    ARRAY['localhost', '127.0.0.1'],
    TRUE,
    NOW()
)
ON CONFLICT ("Slug") DO NOTHING;

-- Default admin user (password: Admin123!)
-- PBKDF2 (SHA-256, 100000 iterations) hash of "Admin123!" = precomputed
INSERT INTO "Users" ("Id", "TenantId", "Email", "PasswordHash", "FullName", "Role", "IsActive", "CreatedAt")
VALUES (
    'b0eebc99-9c0b-4ef8-bb6d-6bb9bd380a22',
    'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11',
    'admin@demo.com',
    'PBKDF2$100000$DvWAXSlKyLL8QGZnJL0xgg==$W0xMq4xRK3gg5VTR3NuARe2pr5/ujoXWMAvT4cF7t4U=',
    'Admin User',
    'Admin',
    TRUE,
    NOW()
)
ON CONFLICT DO NOTHING;

-- Platform administrator for tenant provisioning (password: SuperAdmin123!)
INSERT INTO "Tenants" ("Id", "Name", "Slug", "ApiKey", "AllowedDomains", "IsActive", "CreatedAt")
VALUES (
    'c0ffee00-1234-4000-8000-000000000001',
    'Platform Administration',
    'platform',
    'platform-admin-api-key-12345',
    ARRAY['localhost', '127.0.0.1'],
    TRUE,
    NOW()
)
ON CONFLICT ("Slug") DO NOTHING;

INSERT INTO "Users" ("Id", "TenantId", "Email", "PasswordHash", "FullName", "Role", "IsActive", "CreatedAt")
VALUES (
    'c0ffee00-1234-4000-8000-000000000002',
    'c0ffee00-1234-4000-8000-000000000001',
    'superadmin@pqrs.local',
    'PBKDF2$100000$VL24BLFtEJq/ZOM97Ui/hg==$Vkn657CF5yq2Qz48HBlAJGEGQZ1nzWFLgUwHWgmmXJo=',
    'Platform Administrator',
    'SuperAdmin',
    TRUE,
    NOW()
)
ON CONFLICT DO NOTHING;
