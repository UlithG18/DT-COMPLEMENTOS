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
    "Id"          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "Name"        VARCHAR(200) NOT NULL,
    "Slug"        VARCHAR(200) NOT NULL,
    "ApiKey"      VARCHAR(200) NOT NULL,
    "IsActive"    BOOLEAN NOT NULL DEFAULT TRUE,
    "CreatedAt"   TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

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
    "SubmittedBy"   VARCHAR(300) NOT NULL DEFAULT '',
    "AgentId"       UUID REFERENCES "Users"("Id") ON DELETE SET NULL,
    "CreatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "UpdatedAt"     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS "IX_Tickets_TenantId_Id" ON "Tickets" ("TenantId", "Id");
CREATE INDEX IF NOT EXISTS "IX_Tickets_TenantId_Status" ON "Tickets" ("TenantId", "Status");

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
-- SEED DATA (default tenant for development)
-- ============================================================

INSERT INTO "Tenants" ("Id", "Name", "Slug", "ApiKey", "IsActive", "CreatedAt")
VALUES (
    'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11',
    'Demo Tenant',
    'demo',
    'demo-api-key-12345',
    TRUE,
    NOW()
)
ON CONFLICT ("Slug") DO NOTHING;

-- Default admin user (password: Admin123!)
-- SHA256 hash of "Admin123!" = precomputed
INSERT INTO "Users" ("Id", "TenantId", "Email", "PasswordHash", "FullName", "Role", "IsActive", "CreatedAt")
VALUES (
    'b0eebc99-9c0b-4ef8-bb6d-6bb9bd380a22',
    'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11',
    'admin@demo.com',
    'JAvlGPWSk1HWhI0QCh4W1cXrzYkEI0N8pBZflNtFhyc=',
    'Admin User',
    'Admin',
    TRUE,
    NOW()
)
ON CONFLICT DO NOTHING;
