# PQRS Platform - Technical Handover Document (Technical Transfer)

> **Purpose**: This document is a complete technical transfer for a new agent continuing work on the PQRS Platform. It captures the current state, all decisions made, how to run/test everything, and what remains to verify. Read this fully before modifying any code.

**Doc location**: `contexto/TECHNICAL_HANDOVER.md`
**Last updated**: 2026-08-28

---

## 1. What this project is

A multi-tenant SaaS platform for managing **PQRS** (Petitions, Complaints, Claims, Suggestions) under the **Riwi employability training assessment**. It includes:

- **Backend**: ASP.NET Core (Web API)
- **Database**: PostgreSQL 16 + pgvector (vector embeddings)
- **AI / RAG**: OpenAI embeddings + chat completions for RAG answers and automatic ticket triage
- **Widget**: Vanilla JS embeddable widget (Shadow DOM)
- **Real-time**: SignalR ticket notifications
- **Deployment**: Docker Compose

**Guiding principle** (from `AGENTS.md`): The assessment rubric in `contexto/Rubrica.docx` is the source of truth. Aims to maximize rubric compliance with the least complexity. English for all code/content. Multi-tenant isolation is critical.

---

## 2. Environment & Tooling (IMPORTANT)

- **OS**: Windows, PowerShell 5.1 (not bash)
- **Shell MUST use**: `command1; if ($?) { command2 }` (PowerShell does NOT support `&&`)
- **Do NOT use `cd` in commands**; use the `workdir` parameter instead
- **No Python, No Node, No npm, No Docker CLI available** on this machine
- **Available**: .NET SDK version **10.0.400**
- **Temp work dir**: `C:\Users\rosel\AppData\Local\Temp\opencode` (pre-approved)
- Conversation language with the user: **Spanish**
- **Do not add code comments unless asked**

---

## 3. Project structure

```
Prueba de Desempeño/
├── AGENTS.md                     # Agent operating rules
├── README.md                     # User-facing docs (up to date)
├── docker-compose.yml            # postgres + api (SD updated for db-first)
├── Dockerfile                    # multi-stage .NET 10 build
├── database/
│   └── init.sql                  # *** DATABASE FIRST schema (source of truth DB) ***
├── contexto/
│   ├── Assesment empleabilidad.pdf   # Main assessment doc (PDF NOT fully extractable)
│   ├── Rubrica.docx                  # Scoring rubric (5 components, 100 pts)
│   ├── Explicación.docx              # Assessment explanation
│   └── TECHNICAL_HANDOVER.md         # THIS FILE
├── src/
│   ├── PQRSPlatform.Domain/          # Entities, enums, interfaces (clean, no deps)
│   ├── PQRSPlatform.Application/     # Services, DTOs, business logic
│   ├── PQRSPlatform.Infrastructure/  # EF Core, repos, OpenAI, JWT, CurrentTenant
│   └── PQRSPlatform.API/             # Controllers, Program.cs, middleware, SignalR hub
├── tests/
│   └── PQRSPlatform.Tests/           # Unit tests
└── widget/
    ├── pqrswidget.js                 # Vanilla JS widget (canonical)
    └── example.html                  # Embedding demo
```

Solution file: `PQRSPlatform.slnx`

---

## 4. Architecture

Clean Architecture, dependency direction **Domain → Application → Infrastructure → API**.

| Project | Responsibility | Key files |
|---|---|---|
| **Domain** | Entities, enums, interfaces (dependencies only on `Pgvector`) | `Entities/` (5), `Enums/` (5), `Interfaces/IAiService.cs` |
| **Application** | Services, DTOs, business rules | `Services/` (TicketService, KnowledgeBaseService, AiChatService, AuthService) |
| **Infrastructure** | `AppDbContext`, repos, `OpenAiService`, `JwtTokenService`, `CurrentTenant` | `Data/AppDbContext.cs`, `Extensions/ServiceCollectionExtensions.cs` |
| **API** | `Program.cs`, controllers, `TenantMiddleware`, `TicketHub` | `Controllers/` (4), `Middlewares/`, `Hubs/TicketHub.cs` |

DI wiring:
- Infrastructure done in `ServiceCollectionExtensions.AddInfrastructureServices()` (registers DbContext, HttpClient for `OpenAiService`, all repos, `ITokenService`, `ICurrentTenant`).
- Application done in `AddApplicationServices()` (from `Application/Extensions`).
- API registers CORS, JWT auth, Swagger, SignalR, middleware.

### Domain entities (5)
- **Tenant**: Id, Name, Slug, ApiKey, IsActive, CreatedAt
- **User**: Id, TenantId, Email, PasswordHash, FullName, Role (Admin/Agent), IsActive, CreatedAt → FK Tenant
- **Ticket**: Id, TenantId, Title, Description, Type, Priority, Status, Sentiment, Summary, SubmittedBy, AgentId, CreatedAt, UpdatedAt → FK Tenant, FK User(Agent); nav ICollection<TicketResponse>
- **KnowledgeArticle**: Id, TenantId, Title, Content, Category, **Embedding (vector(1536))**, CreatedAt, UpdatedAt → FK Tenant
- **TicketResponse**: Id, TicketId, TenantId, Message, AuthorId, IsFromAgent, CreatedAt → FK Ticket, FK User(Author)

### Enums
- `UserRole`: Admin, Agent
- `TicketType`: Question, Complaint, Claim, Suggestion, Other
- `TicketPriority`: Low, Medium, High, Critical
- `TicketStatus`: Open, InProgress, Resolved, Escalated
- `Sentiment`: Positive, Neutral, Negative

---

## 5. Database — DATABASE FIRST (recent change)

**Decision**: Migrated away from EF Core Code-First (migrations) to **Database First** per user request. User dislikes migrations and prefers the database defined explicitly.

### Current state
- **`database/init.sql`** is the single source of truth for the schema. It:
  1. Enables `CREATE EXTENSION IF NOT EXISTS vector`
  2. Creates ENUM types (`user_role`, `ticket_type`, `ticket_priority`, `ticket_status`, `sentiment_type`) with `DO $$ BEGIN ... EXCEPTION WHEN duplicate_object` guard
  3. Creates all 5 tables with FKs and `gen_random_uuid()` defaults, `TIMESTAMPTZ` defaults to `NOW()`
  4. Creates **B-Tree composite indexes** `(TenantId, Id)` on all tables, `(TenantId, Email)` unique on Users, `(TenantId, Status)` on Tickets, `(TenantId, Category)` on KnowledgeArticles
  5. Creates **HNSW vector index** on `KnowledgeArticles.Embedding` with `vector_cosine_ops` (`m=16, ef_construction=64`)
  6. Seeds **demo tenant** (`a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11`, slug `demo`, apikey `demo-api-key-12345`) and **admin user** (`b0eebc99-9c0b-4ef8-bb6d-6bb9bd380a22`, email `admin@demo.com`, role Admin) with precomputed SHA256 hash of `Admin123!`

### Removed (no longer exist)
- `Migrations/` folder (EF Core migration files)
- `AppDbContextFactory.cs`
- NuGet package `Microsoft.EntityFrameworkCore.Design` from Infrastructure

### AppDbContext
- `AppDbContext.cs` now has **no migration/database-update logic**. It calls `modelBuilder.HasPostgresExtension("vector")` and configures all entities, enums (stored as strings via `HasConversion<string>()`), FK behaviors (`Cascade` for Tenant, `SetNull` for Agent/Author), composite indexes, and **EF Core global query filters** (`HasQueryFilter(t => t.Tenant!.IsActive)` on User/Ticket/KnowledgeArticle).
- Column types confirmed in `OnModelCreating`: `Embedding` is `HasColumnType("vector(1536)")`.

### How the schema gets applied
- In Docker: `docker-compose.yml` mounts `./database/init.sql:/docker-entrypoint-initdb.d/01-init.sql`. Postgres runs it on first container start (**only when the volume is empty**).
- **To modify schema**: edit `init.sql`, then `docker-compose down -v`, then `docker-compose up -d`.
- NOTE: In `ServiceCollectionExtensions.cs`, the Npgsql options still call `npgsql.MigrationsAssembly(...)`. This is harmless but can be considered for cleanup; it does not run migrations. Since MigrationsAssembly was removed of `Design` package, verify this doesn't break — build currently succeeds (see §10). **Confirm at runtime** there's no attempt to run migrations.

---

## 6. AI / RAG Implementation

Full RAG flow implemented and real (not simulated).

### Components
- **`OpenAiService`** (`Infrastructure/Services/OpenAiService.cs`) implements `IAiService`:
  - `GenerateEmbeddingAsync(text)` → POST `/v1/embeddings` using `OPENAI_MODEL` (default `text-embedding-3-small`), returns `float[]`
  - `ClassifyTicketAsync(description)` → POST `/v1/chat/completions`, returns JSON `{type, priority, sentiment, summary}`, parsers enums, temperature 0.2
  - `SearchKnowledgeBaseAsync(embedding, tenantId, topK)` → EF query on `KnowledgeArticles` filtered by `TenantId`, computes cosine distance (`a.Embedding.CosineDistance(queryVector)`), orders desc, takes topK
  - `GenerateRagResponseAsync(userMessage, knowledgeContext)` → chat completion with system prompt; if no context uses a fallback "no results" prompt; if context present grounds response in KB
- **`AiChatService`** (`Application/Services/AiChatService.cs`): orchestrates RAG + threshold + auto-ticket creation for complaints/claims.
- **`KnowledgeBaseService`** (`Application/Services/`): CRUD + embeddings on articles.
- **Threshold**: env var `RAG_SIMILARITY_THRESHOLD` (default `0.7`). Results below are filtered out.
- **Model config**: `OPENAI_CHAT_MODEL` (default `gpt-4o-mini`), `OPENAI_MODEL` (embeddings).

### Prompts documented
- Chat response prompt and triage classification prompt logic documented in README §"RAG Prompt Design".

---

## 7. Multi-Tenancy & Security

- **`TenantMiddleware`** (`API/Middlewares/TenantMiddleware.cs`) resolves tenant:
  1. Authenticated endpoints: JWT `tenant_id` claim
  2. Widget endpoints: `X-Tenant-Id` header OR `apikey` query parameter
- **EF Core global query filters** + repository-level filters enforce isolation at DB level. **Never rely on frontend filters.**
- **JWT**: issued by `AuthController`/`AuthService`, validated in `Program.cs` (Issuer, Audience, Lifetime, SigningKey), symmetric key from `JWT_SECRET` (min 32 chars).
- **CORS**: policy "DynamicCors" driven by `CORS_ORIGINS` env var (comma-separated) → `WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()`. This is configurable-per-deployment, not DB-per-tenant (acceptable trade-off).
- **Secrets**: all via env vars; no secrets hardcoded in code/repo (demo seed contains only a demo apikey, dev JWT default).

---

## 8. API Endpoints

### Public (Widget) — no JWT
| Method | Endpoint |
|---|---|
| POST | `/api/widget/chat` |
| POST | `/api/widget/ticket` |

Widget auth: `X-Tenant-Id` header or `apikey` query param.

### Protected (JWT required)
| Method | Endpoint |
|---|---|
| POST | `/api/auth/login`, `/api/auth/register` |
| GET | `/api/tickets`, `/api/tickets/{id}` |
| POST | `/api/tickets`, `/api/tickets/{id}/triage` |
| PUT | `/api/tickets/{id}/status` |
| GET | `/api/knowledge`, `/api/knowledge/{id}`, `/api/knowledge/search` |
| POST | `/api/knowledge` |
| PUT | `/api/knowledge/{id}` |
| DELETE | `/api/knowledge/{id}` |

### SignalR
- Hub `TicketHub` at `/hubs/tickets`. `[Authorize]`. Groups by `tenant_{tenantId}`. On connect, auto-joins group from JWT `tenant_id` claim. Methods: `JoinTenantGroup`, `NotifyTicketCreated`, `NotifyTicketUpdated` (broadcast to tenant group).

---

## 9. Widget (Vanilla JS)

- File: `widget/pqrswidget.js` (canonical). Served at `/widget/pqrswidget.js` by API (static file — verify this mapping).
- **Shadow DOM** (`attachShadow({mode:'open'})`) for style isolation.
- **Vanilla JS only** — NO framework (assessment requires this).
- **Two phases**: chat (`_phase='chat'`) and ticket form (`showTicketForm()`).
- **Prefixed classes** (all start `pqrs-`) to avoid host-page collisions.
- **Async states**: loading spinner, success, error messages; `fetch()`/`async` — resilient to API/network errors.
- **Embedding**: one script tag:
  ```html
  <script src="http://localhost:5000/widget/pqrswidget.js"
          data-tenant-id="YOUR_TENANT_ID" data-api-url="http://localhost:5000"></script>
  ```

---

## 10. Build & Verification Status

### Current build
- `dotnet build PQRSPlatform.slnx` → **0 errors** ✅ (last verified after db-first migration)

### How to run / test on this machine (NO Docker make-real available)
```powershell
# Build
dotnet build PQRSPlatform.slnx

# Test (unit tests)
dotnet test tests/PQRSPlatform.Tests

# Run API (needs DB + env vars)
# Note: no PG/Pgvector locally preinstalled; docker-compose is the intended path though Docker CLI is NOT available here
```

### Known considerations / open items
1. **Runtime database creation**: Since there are no migrations now, the schema is applied **only** by the Docker init script. For local dev, either run Postgres with pgvector and apply `database/init.sql` manually, or use `EnsureCreated()` on startup. **Not yet wired** — decide whether to add a dev-time bootstrap (e.g., run `init.sql` on startup in Development) so the API works outside Docker. **This is the main gap to resolve.**
2. `MigrationsAssembly` remnant in `ServiceCollectionExtensions.cs` — verify it doesn't cause issues; consider removing for cleanliness.
3. Confirm Swagger/static widget file serving works at runtime.
4. Verify SignalR + JWT handshake works (needs running system).

### Rubric estimate (from last full review)
| Component | Max | Est. |
|---|---|---|
| Backend | 25 | 20 |
| Database | 20 | 16 |
| IA/RAG | 25 | 22 |
| Widget | 15 | 15 |
| Architecture | 15 | 15 |
| **Total** | **100** | **~88** |

Full per-criterion verification tables are in the previous session's summary (see §12).

---

## 11. Environment variables (canonical list)

| Variable | Purpose | Default |
|---|---|---|
| `DATABASE_URL` | Npgsql connection string | `Host=localhost;Port=5432;Database=pqrs_platform;Username=postgres;Password=postgres` |
| `JWT_SECRET` | Symmetric signing key (auto-loaded into `Jwt:Secret`) | required (dev fallback in compose) |
| `OPENAI_API_KEY` | OpenAI key (maps to `OpenAi:ApiKey`) | - |
| `OPENAI_MODEL` | Embeddings model | `text-embedding-3-small` |
| `OPENAI_CHAT_MODEL` | Chat model for RAG responses | `gpt-4o-mini` |
| `CORS_ORIGINS` | Allowed origins comma-separated | `*` (compose) / `http://localhost:3000` (code) |
| `RAG_SIMILARITY_THRESHOLD` | Min cosine similarity for RAG context | `0.7` |

Also read from `appsettings.json` via `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Secret`, `OpenAi:ApiKey`, `OpenAi:Model`, `Cors:Origins`, `ConnectionStrings:DefaultConnection`.

---

## 12. Session history (decisions & fixes made)

- Built complete Clean Architecture scaffold (Domain/Application/Infrastructure/API/Tests) in `PQRSPlatform.slnx`.
- Implemented 5 entities + 5 enums + `IAiService`.
- Implemented application services, infrastructure, JWT auth, CORS, SignalR, swagger.
- Built vanilla-JS widget with Shadow DOM, 2 phases, async states; added `example.html`.
- Added multi-stage Dockerfile + docker-compose (postgres pgvector + api) with healthcheck.
- Fixed gap: added HNSW vector index (was missing) now in `database/init.sql`.
- Fixed gap: RAG now actually calls OpenAI chat with KB context (`GenerateRagResponseAsync`).
- Made `RAG_SIMILARITY_THRESHOLD` configurable.
- Added `apikey` query param support in TenantMiddleware.
- Documented prompts + threshold in README.
- **Recent**: Converted from EF migrations to **Database First** (`database/init.sql`), removed `Migrations/`, `AppDbContextFactory.cs`, `Microsoft.EntityFrameworkCore.Design`. Build = 0 errors.
- Full rubric review → ~88/100 estimated; remaining top candidate for improvement is dev-time DB bootstrap (see §10 open item #1).

---

## 13. AGENTS.md operating rules (abbreviated)

- Act as autonomous lead developer; don't ask about frameworks unless genuinely undecidable.
- Read `contexto/` (assessment + rubric) as source of truth before work.
- Priorities: mandatory requirements > multi-tenant security > end-to-end function > high-value rubric > stability > code quality > docs > visuals.
- English ONLY for code/comments/content.
- Yes, existing code is a base to evaluate, not authority; fix bugs found.
- **Testing rule**: don't consider done because it compiles — build, test, run, test flows, fix, retest. Priorities: auth, authz, tenant isolation, RAG, vector search, ticket CRUD, triage, widget, CORS, Docker, errors.
- Verify rubric before finalizing; don't claim something verified you didn't check.

---

## 14. Recommended next steps (for the incoming agent)

1. **Resolve the #1 open item**: add dev-time DB bootstrap (apply `database/init.sql` on startup in Development, or use `EnsureCreated()`) so the API is functional without Docker. This also lets you actually run + test flows.
2. Clean up the `MigrationsAssembly` remnant in `ServiceCollectionExtensions.cs`.
3. Run the app (if DB available) and verify: auth login, tenant isolation on tickets, RAG flow, widget chat + ticket, SignalR notification, CORS.
4. Run unit tests (`dotnet test tests/PQRSPlatform.Tests`).
5. If the user wants a higher rubric score, consider: true per-tenant CORS from DB and documenting index/partitioning rationale; otherwise current state is solid (~88/100).
6. Keep README and this handover doc up to date.
