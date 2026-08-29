# PQRS Platform - Technical Handover Document (Technical Transfer)

> **Purpose**: This document is a complete technical transfer for a new agent continuing work on the PQRS Platform. It captures the current state, all decisions made, how to run/test everything, and what remains to verify. Read this fully before modifying any code.

**Doc location**: `contexto/TECHNICAL_HANDOVER.md`
**Last updated**: 2026-08-28

---

## 1. What this project is

A multi-tenant SaaS platform for managing **PQRS** (Petitions, Complaints, Claims, Suggestions) under the **Riwi employability training assessment**. It includes:

- **Backend**: ASP.NET Core (Web API, .NET 10)
- **Database**: PostgreSQL 16 + pgvector (vector embeddings)
- **AI / RAG**: OpenAI embeddings + chat completions for RAG answers and automatic ticket triage
- **Widget**: Vanilla JS embeddable widget (Shadow DOM) with Yes/No deflection flow
- **Real-time**: SignalR ticket notifications
- **Deployment**: Docker Compose

**Guiding principle** (from `AGENTS.md`): The assessment rubric in `contexto/Rubrica.docx` is the source of truth. Maximize rubric compliance with the least complexity. English for all code/content. Multi-tenant isolation is critical.

---

## 2. Environment & Tooling (IMPORTANT)

- **OS**: Windows, PowerShell 5.1 (not bash)
- **Shell MUST use**: `command1; if ($?) { command2 }` (PowerShell does NOT support `&&`)
- **Do NOT use `cd` in commands**; use the `workdir` parameter instead
- **No Python, No Node, No npm** on this machine
- **Available**: .NET SDK version **10.0.400** and Docker Compose
- **Temp work dir**: `C:\Users\rosel\AppData\Local\Temp\opencode` (pre-approved)
- Conversation language with the user: **Spanish**
- **Do not add code comments unless asked**
- **Application Control caveat**: Windows "Application Control" intermittently blocks freshly-built DLLs in the test host (error 0x800711C7, `FileLoadException`). `dotnet build` always succeeds; `dotnet test`/`dotnet vstest` may fail to LOAD a given assembly (e.g., `PQRSPlatform.Infrastructure.dll` or `PQRSPlatform.API.dll`) for a period. This is environmental, NOT a code defect. A run that loads the assemblies passes all assertion-based tests (see §10).

---

## 3. Project structure

```
Prueba de Desempeño/
├── AGENTS.md                     # Agent operating rules
├── README.md                     # User-facing docs (up to date)
├── docker-compose.yml            # postgres + api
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
│   ├── PQRSPlatform.Infrastructure/  # EF Core, repos, OpenAI, JWT, CurrentTenant, CORS provider
│   └── PQRSPlatform.API/             # Controllers, Program.cs, middleware, SignalR hub
├── tests/
│   └── PQRSPlatform.Tests/           # Unit tests (24 tests, manual fakes)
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
| **Domain** | Entities, enums, interfaces (dependencies only on `Pgvector`) | `Entities/` (6), `Enums/` (5), `Interfaces/` |
| **Application** | Services, DTOs, business rules | `Services/` (TicketService, KnowledgeBaseService, AiChatService, AuthService) |
| **Infrastructure** | `AppDbContext`, repos, `OpenAiService`, `JwtTokenService`, `CurrentTenant`, `TenantCorsPolicyProvider` | `Data/`, `Extensions/`, `Services/`, `Cors/` |
| **API** | `Program.cs`, controllers, `TenantMiddleware`, `TicketHub` | `Controllers/` (4), `Middlewares/`, `Hubs/` |

DI wiring:
- Infrastructure in `ServiceCollectionExtensions.AddInfrastructureServices()`: DbContext, `AddHttpClient<IAiService, OpenAiService>` (typed client), all repos (incl. `ITicketDeflectionRepository`), `ITokenService`, `ICurrentTenant`.
- Application in `AddApplicationServices()`.
- API registers JWT auth, Swagger, SignalR, `TenantCorsPolicyProvider` (registered as `ICorsPolicyProvider` **scoped**, see §6), pipeline.

### Domain entities (6)
- **Tenant**: Id, Name, Slug, ApiKey, **AllowedDomains (`TEXT[]`)**, IsActive, CreatedAt
- **User**: Id, TenantId, Email, PasswordHash (PBKDF2), FullName, Role, IsActive, CreatedAt
- **Ticket**: Id, TenantId, Title, Description, Type, Priority, Status, Sentiment, Summary, **CustomerName, CustomerEmail, ResolvedByRag**, SubmittedBy, AgentId, CreatedAt, UpdatedAt
- **KnowledgeArticle**: Id, TenantId, Title, Content, Category, **Embedding (vector(1536))**, CreatedAt, UpdatedAt
- **TicketResponse**: Id, TicketId, TenantId, Message, AuthorId, IsFromAgent, CreatedAt
- **TicketDeflection**: Id, TenantId, Message, CreatedAt (deflection metric, no ticket created)

### Enums
- `UserRole`: Admin, Agent — `TicketType`: Question, Complaint, Claim, Suggestion, Other
- `TicketPriority`: Low, Medium, High, Critical — `TicketStatus`: Open, InProgress, Resolved, Escalated
- `Sentiment`: Positive, Neutral, Negative

---

## 5. Database — DATABASE FIRST

**Decision**: Database First. `database/init.sql` is the single source of truth.

### Current state
- `database/init.sql`:
  1. `CREATE EXTENSION IF NOT EXISTS vector`
  2. ENUM types with `duplicate_object` guards
  3. Tables with FKs and `gen_random_uuid()` defaults
  4. **B-Tree indexes**: `(TenantId, Id)` on all tables, `(TenantId, Email)` unique on Users, **`(TenantId, Status)` and `(TenantId, Priority)`** on Tickets, `(TenantId, Category)` on KnowledgeArticles
  5. **HNSW vector index** on `KnowledgeArticles.Embedding` (`vector_cosine_ops`, m=16, ef_construction=64)
  6. Seeds demo tenant (slug `demo`, apikey `demo-api-key-12345`, `AllowedDomains` = `['localhost','127.0.0.1']`) and admin user (`admin@demo.com`) with a **PBKDF2 hash of `Admin123!`** (format `PBKDF2$100000$<salt>$<hash>`)
  7. Uses `ADD COLUMN IF NOT EXISTS` guard clauses so re-runs on an existing DB upgrade in place

### AppDbContext
- `AppDbContext.cs` has no migration logic. Configures native PostgreSQL ENUM mappings, pgvector support, FK behaviors, composite indexes, global query filters (`HasQueryFilter(t => t.Tenant!.IsActive)`), `AllowedDomains` as `text[]`, and `DbSet<TicketDeflection>`. `ServiceCollectionExtensions` calls `UseVector()` and maps the native ENUMs with `NpgsqlNullNameTranslator` because the SQL seed values use PascalCase (`Admin`, `Medium`, etc.).

### How the schema gets applied
- Docker: `./database/init.sql` mounted to `/docker-entrypoint-initdb.d/01-init.sql` (runs only when the volume is empty).
- **To modify schema**: edit `init.sql`, then `docker-compose down -v`, then `docker-compose up -d`.
- Dev-time bootstrap WITHOUT Docker is NOT wired (see §10 open item #2).

---

## 6. AI / RAG Implementation

Real RAG flow, not simulated.

### Components
- **`OpenAiService`** (`Infrastructure/Services/OpenAiService.cs`) implements `IAiService`:
  - Injects `IConfiguration`; reads `OPENAI_API_KEY` (or `OpenAi:ApiKey`) and sets `Authorization: Bearer` header once; `BaseAddress = https://api.openai.com/`; uses relative paths.
  - `GenerateEmbeddingAsync` → `OPENAI_EMBEDDING_MODEL` (fallback `OpenAi:EmbeddingModel`, default `text-embedding-3-small`).
  - `ClassifyTicketAsync` / `GenerateRagResponseAsync` → `OPENAI_CHAT_MODEL` (fallback `OpenAi:Model`, default `gpt-4o-mini`). Triage response is parsed as JSON with a markdown-fence-stripping fallback (`ExtractJsonObject`).
  - `SearchKnowledgeBaseAsync` orders by **`1 - CosineDistance`** descending (similarity), filtered by `TenantId`.
- **`AiChatService`** (`Application/Services/AiChatService.cs`): embeds message, searches KB, filters by `RAG_SIMILARITY_THRESHOLD`, builds context, generates response. Returns `ChatResponse { Reply, HasContext }`. **No auto-ticket creation** — ticket creation now only happens via the deflection flow (see Widget).
- **`TicketService`**: `CreateTicketAsync` runs **automatic triage on persistence** (provider failure → safe defaults Other/Medium/Neutral). Supports `GET` filters by status/priority. `RecordDeflectionAsync` increments the per-tenant deflection count without creating a ticket.
- **Similarity semantics**: `Similarity = 1 - CosineDistance` (higher = more similar). Threshold default `0.7`; the local Docker demo uses `RAG_SIMILARITY_THRESHOLD=0.6` so the seeded refund example is retrieved reliably.

---

## 7. Multi-Tenancy & Security

- **`TenantMiddleware`** resolves tenant: JWT `tenant_id` claim (authenticated) → `X-Tenant-Id` header → `apikey` query param.
- **Repository/service-level filters** enforce isolation on read/write/search/update/delete and on vector searches. `CurrentTenant` reads from `HttpContext.Items` or claims.
- **JWT**: `JwtTokenService` reads `Jwt:Secret`/`Jwt:Issuer`/`Jwt:Audience` from config (default issuer/audience `PQRSPlatform`), matching `Program.cs` validation. `Program.cs` copies the `JWT_SECRET` environment value into `Jwt:Secret` so signing and validation use the same key. **Historical bugs fixed**: token was hardcoded to lowercase `pqrs-platform`, and Docker signing/validation could otherwise use different secrets, causing 401 on every protected call.
- **CORS — dynamic per tenant** (`Infrastructure/Cors/TenantCorsPolicyProvider.cs`, registered as `ICorsPolicyProvider` **scoped**, since it depends on the scoped `ITenantRepository` — registering it as singleton throws `InvalidOperationException: Cannot resolve scoped service ... from root provider`): on each request with an `Origin`, resolves the tenant by `AllowedDomains` host match and returns a policy allowing that exact origin, all **methods** (`Methods: *` — required or the browser blocks preflight), all headers and credentials. `CORS_ORIGINS` env serves as a dev origin allow-list fallback.
- **SignalR** (`Hubs/TicketHub.cs`): `[Authorize]`; on connect auto-joins `tenant_{tenant_id}` from the JWT claim; `JoinTenantGroup`/`NotifyTicketCreated`/`NotifyTicketUpdated` **only use the caller's own tenant claim** (previously a client could pass an arbitrary tenant id — fixed).
- **Passwords**: PBKDF2 (SHA-256, 100 000 iterations, 16-byte random salt) replacing the former unsalted SHA-256.
- **Secrets**: env vars / config only; no secrets in code (demo seed credentials are non-secret dev values).

---

## 8. API Endpoints

### Public (Widget) — tenant-scoped, no JWT
| Method | Endpoint | Notes |
|---|---|---|
| POST | `/api/v1/widget/rag-search` | `{ message }` → `{ reply, hasContext }` |
| POST | `/api/v1/widget/deflections` | `{ message }` → `{ deflectedTicketCount }` |
| POST | `/api/v1/widget/tickets` | `{ title, description, customerName, customerEmail }` |

Widget auth: `X-Tenant-Id` header or `apikey` query param.

### Protected (JWT required)
| Method | Endpoint |
|---|---|
| POST | `/api/v1/auth/login`, `/api/v1/auth/register` |
| GET | `/api/v1/tickets?status=&priority=` (filters optional) |
| GET | `/api/v1/tickets/{id}` |
| POST | `/api/v1/tickets` (auto-triage) |
| PUT | `/api/v1/tickets/{id}/status` |
| POST | `/api/v1/tickets/{id}/triage` |
| GET | `/api/v1/kb-articles`, `/api/v1/kb-articles/{id}`, POST, PUT, DELETE |
| POST | `/api/v1/kb-articles/search` |

### SignalR
- `TicketHub` at `/hubs/tickets`. `[Authorize]`. Groups `tenant_{tenantId}` derived from the JWT claim only.

### Static files
- API serves `widget/pqrswidget.js` and `widget/example.html` (committed as physical files under `src/PQRSPlatform.API/wwwroot/widget/`, kept in sync with the canonical `widget/` copies; `app.UseStaticFiles()` enabled). A previous `csproj` `<None Link="wwwroot\...">` workaround broke the Docker Linux build (`MSB3030: Could not copy ... /src/widget/...`) and was removed.
- API serves the visual authentication console from `wwwroot/auth/` at `/` and `/auth/index.html` (with `/auth` redirect). It connects Login/Register to `/api/v1/auth/...`, stores the JWT in browser storage, and loads the authenticated ticket queue.
- API serves the authenticated operations dashboard from `wwwroot/dashboard/` at `/dashboard/index.html`. It provides overview metrics, ticket search/filter/detail/status/triage actions, knowledge article CRUD, deflection metrics, and links to the widget and Swagger.
- API serves the SuperAdmin platform dashboard from `wwwroot/platform/` at `/platform/index.html` (with `/platform` redirect). It calls the SuperAdmin-only `/api/v1/platform/tenants` endpoint to list workspaces and provision a tenant plus its first Admin in one operation.

---

## 9. Widget (Vanilla JS)

- File: `widget/pqrswidget.js` (canonical). Served by the API at `/widget/pqrswidget.js`.
- **Shadow DOM** for style isolation; prefixed `pqrs-` classes; pure vanilla JS.
- **Flow**: chat (`/api/v1/widget/rag-search`) → bot answer → if `hasContext`, show **Yes/No** "Did this answer your question?":
  - **Yes** → `POST /api/v1/widget/deflections` (records deflection metric, NO ticket).
  - **No** → ticket form (**Name, Email, Subject, Description**) → `POST /api/v1/widget/tickets`.
  - No context found → "+ Create a support ticket" button (form).
- **States**: loading spinner, sending disable, system success, error, and network-failure handling (UI stays usable).
- **Embedding** (both `data-tenant` and `data-tenant-id` supported):
  ```html
  <script src="http://localhost:5000/widget/pqrswidget.js"
          data-tenant="YOUR_TENANT_ID" data-api-url="http://localhost:5000"></script>
  ```

---

## 10. Build & Verification Status

### Current build
- `dotnet build PQRSPlatform.slnx` → **0 warnings, 0 errors** ✅ (verified after all fixes).

### Tests
- **24 unit tests** in `tests/PQRSPlatform.Tests`, using **manual fakes** (no mocking packages). Coverage: registration/login + PBKDF2 (incl. acceptance of the `init.sql` seed hash), JWT issuer/audience alignment + rejection of a mismatched issuer, RAG `HasContext` threshold behavior + tenant isolation, auto-triage applied/fallback, ticket status/priority filters, per-tenant tick/deflection isolation, dynamic CORS allow/deny.
- Command: `dotnet test` (or `dotnet vstest artifacts\test-publish\PQRSPlatform.Tests.dll`).
- **Environment caveat**: Windows Application Control intermittently blocks loading freshly-built assemblies in the test host (`FileLoadException`, 0x800711C7) — e.g., a run where `PQRSPlatform.Infrastructure.dll` was blocked: **18/24 passed, 6 failed (all are `FileLoadException`, no assertion failures)**. An earlier run with only `API.dll` blocked: **21/24 passed**. The suite is expected to pass 24/24 in a normal environment.

### How to run
```powershell
dotnet build PQRSPlatform.slnx
dotnet test
# API needs Postgres+pgvector (docker-compose) + env vars (OPENAI_API_KEY, JWT_SECRET)
# In non-Production `dotnet run`, the API also loads a root `.env` automatically.
```

---

## 11. Environment variables (canonical list)

| Variable | Purpose | Default |
|---|---|---|
| `DATABASE_URL` | Npgsql connection string | `Host=localhost;Port=5432;Database=pqrs_platform;Username=postgres;Password=postgres` |
| `JWT_SECRET` | Symmetric signing key (maps to `Jwt:Secret`) | required (dev fallback in compose) |
| `OPENAI_API_KEY` | OpenAI key (maps to `OpenAi:ApiKey`) | - |
| `OPENAI_EMBEDDING_MODEL` | Embeddings model | `text-embedding-3-small` |
| `OPENAI_CHAT_MODEL` | Chat model (triage + RAG responses) | `gpt-4o-mini` |
| `CORS_ORIGINS` | Development CORS origins (comma-separated) | `http://localhost:3000,http://localhost:5173` |
| `RAG_SIMILARITY_THRESHOLD` | Min similarity (1 - cosine distance) for RAG context | `0.7` |

Also read from `appsettings.json`: `Jwt:Secret/Issuer/Audience/ExpirationMinutes`, `OpenAi:ApiKey/Model/EmbeddingModel`, `Cors:Origins`, `ConnectionStrings:DefaultConnection`.

---

## 12. Session history (decisions & fixes made)

Latest session (2026-08-28):
1. **JWT fix**: token issuer/audience now read from config (`PQRSPlatform`), fixing 401 on all protected endpoints.
2. **RAG fix**: similarity = `1 - cosine_distance`, ordered descending in repo + `OpenAiService`; `AiChatService` filters `>= threshold` correctly.
3. **OpenAI fixes**: typed `HttpClient` now sends `Authorization: Bearer`; distinct `OPENAI_EMBEDDING_MODEL` / `OPENAI_CHAT_MODEL` env vars (embedding model is no longer the chat model); BaseAddress + relative URLs; robust JSON parse (strips markdown fences) in triage.
4. **Assessment flow**: routes renamed to literal `/api/v1/...` (`widget/rag-search`, `widget/deflections`, `widget/tickets`, `auth/login`, `auth/register`, `tickets`, `tickets/{id}/status|triage`, `kb-articles/...`); widget uses Yes/No deflection flow; removed auto-ticket creation from chat; added `TicketDeflections` entity/table/repo/service/endpoint.
5. **Tickets**: added `CustomerName`, `CustomerEmail`, `ResolvedByRag`; **auto-triage at persistence** with provider-failure fallback; `GET /api/v1/tickets` filters by `status`/`priority`; `(TenantId, Priority)` index added; DTO/entity updated.
6. **Multi-tenant CORS**: `TenantCorsPolicyProvider` (Infrastructure) allows origins in tenant `AllowedDomains`; `Tenant.AllowedDomains` column added (`TEXT[]`); `ITenantRepository.GetByDomainAsync`.
7. **SignalR isolation fix**: hub methods now only group/broadcast using the caller's JWT tenant claim (could previously join an arbitrary tenant group).
8. **PBKDF2**: password hashing upgraded (format `PBKDF2$100000$...`); seed hash in `init.sql` matches `Admin123!` (verified by test).
9. **Cleanup**: removed duplicate `ICurrentTenant` registration; removed `MigrationsAssembly` remnant; removed unused `openaiModel`/`openaiApiKey` vars; removed unused `Microsoft.Extensions.Http` package (covered by FrameworkReference); added `FrameworkReference Microsoft.AspNetCore.App` to Infrastructure (for the CORS provider).
10. **Static files**: API serves `/widget/pqrswidget.js` and `/widget/example.html`.
11. **Tests**: replaced empty `UnitTest1.cs` with 24 real tests (manual fakes). (Earlier: empty test file.)
12. **Visual application**: added `/auth/index.html` Login/Register and `/dashboard/index.html` with ticket operations, knowledge base CRUD, metrics, JWT session handling, responsive navigation, and widget/API links.
13. **Runtime fixes**: enabled pgvector with `UseVector()`, mapped PostgreSQL native ENUMs with `NpgsqlNullNameTranslator`, synchronized `JWT_SECRET` for token signing/validation, and configured the Docker RAG threshold through `RAG_SIMILARITY_THRESHOLD`.
14. **Platform provisioning**: added `SuperAdmin`, platform tenant seed, `/platform/index.html`, and protected `POST/GET /api/v1/platform/tenants` for workspace creation with the first tenant Admin.

---

## 13. AGENTS.md operating rules (abbreviated)

- Act as autonomous lead developer; don't ask about frameworks unless genuinely undecidable.
- Read `contexto/` (assessment + rubric) as source of truth before work.
- Priorities: mandatory requirements > multi-tenant security > end-to-end function > high-value rubric > stability > code quality > docs > visuals.
- English ONLY for code/comments/content.
- Existing code is a base to evaluate, not authority; fix bugs found.
- **Testing rule**: don't consider done because it compiles — build, test, run, test flows, fix, retest.
- Verify rubric before finalizing; don't claim something verified you didn't check.

---

## 14. Recommended next steps (for the incoming agent)

1. **Run the whole system** where Docker/OpenAI are available: `docker-compose up -d`, login with `admin@demo.com` / `Admin123!`, exercise auth, ticket CRUD + auto-triage, KB article CRUD + search, widget rag-search/deflections/tickets flow, SignalR, and per-tenant CORS (set `AllowedDomains` per tenant and test origin blocking). Confirm triage returns valid JSON from OpenAI (SDK version differences can change chat-completion payload shapes).
2. **Dev-time DB bootstrap (open item)**: consider applying `database/init.sql` on startup in Development (or `EnsureCreated()`) so the API runs without Docker. Not wired yet — decision pending.
3. Run the full test suite in a normal environment (this machine's Application Control intermittently blocks freshly-built DLLs; see §2/§10).
4. If a tenant needs distinct widget behavior, confirm `GetByDomainAsync` multi-tenant matching is sufficient (currently returns the first active tenant matching the host — fine for unique production domains).
5. Keep README and this handover up to date.
