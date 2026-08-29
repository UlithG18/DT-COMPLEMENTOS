# PQRS Platform - Multi-Tenant SaaS

A multi-tenant SaaS platform for PQRS (Petitions, Complaints, Claims, Suggestions) management with AI-powered RAG and automatic ticket triage.

## Architecture

```
src/
  PQRSPlatform.Domain/         # Entities, interfaces, enums
  PQRSPlatform.Application/    # Services, DTOs, business logic
  PQRSPlatform.Infrastructure/ # Database, AI, JWT, repositories
  PQRSPlatform.API/            # Controllers, SignalR, middleware
tests/
  PQRSPlatform.Tests/          # Unit tests
widget/
  pqrswidget.js               # Vanilla JS embeddable widget
```

Clean Architecture with strict separation: Domain -> Application -> Infrastructure -> API.

## Tech Stack

- **Backend**: ASP.NET Core 10 (.NET 10)
- **Database**: PostgreSQL 16 + pgvector
- **Auth**: JWT Bearer
- **Real-time**: SignalR
- **AI**: OpenAI API (embeddings + chat completions)
- **Widget**: Vanilla JavaScript with Shadow DOM
- **Deployment**: Docker Compose

## Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `DATABASE_URL` | PostgreSQL connection string | `Host=localhost;Port=5432;Database=pqrs_platform;Username=postgres;Password=postgres` |
| `JWT_SECRET` | Secret key for JWT signing (min 32 chars) | - |
| `OPENAI_API_KEY` | OpenAI API key | - |
| `OPENAI_CHAT_MODEL` | Chat model for triage and RAG responses | `gpt-4o-mini` |
| `OPENAI_EMBEDDING_MODEL` | Embedding model | `text-embedding-3-small` |
| `CORS_ORIGINS` | Development origins allowed by CORS (comma-separated) | `http://localhost:3000,http://localhost:5173` |
| `RAG_SIMILARITY_THRESHOLD` | Minimum cosine similarity for RAG results (0.0-1.0) | `0.7` |

API keys can also be provided via the `OpenAi:*` configuration section (`appsettings.json`).

## Quick Start

### Docker (Recommended)

```bash
docker-compose up -d
```

This starts:
- PostgreSQL with pgvector on port `5432`
- API on port `5000`

### Local Development

1. Start PostgreSQL with pgvector extension
2. Set environment variables
3. Run:

```bash
dotnet run --project src/PQRSPlatform.API
```

The API will be available at `http://localhost:5000` with Swagger at `/swagger`.

### Visual Pages

- **Login/Register**: `/` or `/auth/index.html`
- **Operations dashboard**: `/dashboard/index.html` (available after authentication)
- **Platform administration**: `/platform/index.html` (SuperAdmin only)
- **Widget demo**: `/widget/example.html`
- The authentication screen connects to `/api/v1/auth/login` and `/api/v1/auth/register`, stores the JWT locally, and redirects to the authenticated operations dashboard.
- The dashboard includes ticket metrics, queue filters, ticket status updates, AI re-triage, knowledge article management, deflection metrics, and links to the widget and API docs.
- SuperAdmins can provision workspaces and their first Admin from the platform dashboard through `POST /api/v1/platform/tenants`.

### Platform Demo Access

```text
Email: superadmin@pqrs.local
Password: SuperAdmin123!
Workspace ID: c0ffee00-1234-4000-8000-000000000001
```

After signing in with this account, the application opens the platform administration dashboard. A normal Admin or Agent opens the tenant operations dashboard instead.

## Database

PostgreSQL with pgvector extension for vector similarity search. Uses a **Database First** approach with a SQL initialization script.

### Schema

The database schema is defined in `database/init.sql` and runs automatically when the PostgreSQL container starts for the first time.

### Entities

- **Tenant** - Multi-tenant organization with allowed domains for CORS
- **User** - Agents and admins within a tenant
- **Ticket** - PQRS tickets with type, priority, status, sentiment, triage summary
- **KnowledgeArticle** - Articles with vector embeddings for RAG
- **TicketResponse** - Ticket response messages
- **TicketDeflection** - Metric recording questions resolved by the RAG assistant

### Initialization

The SQL script:
1. Enables the `vector` extension
2. Creates custom ENUM types
3. Creates all tables with proper constraints
4. Creates B-Tree indexes (`(TenantId, Status)`, `(TenantId, Priority)`, ...) and an HNSW vector index on article embeddings
5. Seeds a demo tenant and admin user (PBKDF2 password hash)

### Modifying the Schema

1. Edit `database/init.sql`
2. Remove the PostgreSQL volume (`docker-compose down -v`)
3. Restart (`docker-compose up -d`)

## API Endpoints

### Public (Widget) - tenant-scoped

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/widget/rag-search` | RAG-powered chat (`{ message }`) |
| POST | `/api/v1/widget/deflections` | Record a resolved question (`{ message }`) |
| POST | `/api/v1/widget/tickets` | Create ticket from widget form |

Widget requests authenticate via the `X-Tenant-Id` header (or `apikey` query parameter).

### Protected (JWT Required)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/auth/login` | Login and get JWT |
| POST | `/api/v1/auth/register` | Register new user |
| GET | `/api/v1/tickets` | List tickets, filter by `status` and `priority` |
| GET | `/api/v1/tickets/{id}` | Get ticket by ID |
| POST | `/api/v1/tickets` | Create ticket (auto-triage) |
| PUT | `/api/v1/tickets/{id}/status` | Update ticket status |
| POST | `/api/v1/tickets/{id}/triage` | AI-powered ticket triage |
| GET | `/api/v1/kb-articles` | List knowledge articles |
| GET | `/api/v1/kb-articles/{id}` | Get article by ID |
| POST | `/api/v1/kb-articles` | Create article |
| PUT | `/api/v1/kb-articles/{id}` | Update article |
| DELETE | `/api/v1/kb-articles/{id}` | Delete article |
| POST | `/api/v1/kb-articles/search` | Vector similarity search |

### SignalR

| Hub | URL | Description |
|-----|-----|-------------|
| TicketHub | `/hubs/tickets` | Real-time ticket notifications |

## Widget Integration

Embed the widget in any website with a single script tag:

```html
<script
  src="http://localhost:5000/widget/pqrswidget.js"
  data-tenant="YOUR_TENANT_ID"
  data-api-url="http://localhost:5000">
</script>
```

`data-tenant-id` is also accepted for compatibility.

### Widget Features

- **Phase 1 (Chat)**: User asks questions, AI responds from knowledge base
- **Feedback**: After an answer, the user selects **Yes** (records a deflection metric, no ticket) or **No** (opens the ticket form with name, email, subject and description)
- **Ticket form**: Creates a ticket only when the assistant did not resolve the question
- **Shadow DOM**: Complete style isolation from host page
- **States**: Loading, sending, success, error and network failure handling

## Multi-Tenant Isolation

Every database query (including vector searches) is filtered by `TenantId` at the data access layer. The tenant is resolved from:

1. **Authenticated endpoints**: JWT `tenant_id` claim
2. **Widget endpoints**: `X-Tenant-Id` header or `apikey` query parameter

SignalR connections are automatically joined to their own tenant group based on the JWT claim.

### Dynamic CORS

CORS is evaluated per-request. When a request arrives with an `Origin` header, the origin's host is matched against the tenant's `AllowedDomains` (`TEXT[]`). Only matching origins receive CORS headers and credentials. `CORS_ORIGINS` acts as an additional allow-list for local development origins.

## AI / RAG Flow

1. User sends message via widget
2. Message is embedded using OpenAI embeddings API
3. Knowledge base is searched using pgvector cosine similarity (`1 - cosine_distance`), filtered by tenant
4. Results above `RAG_SIMILARITY_THRESHOLD` are used as context for OpenAI chat
5. The widget shows the answer and asks whether it was helpful
6. **Yes** records a deflection metric (`TicketDeflections`) without creating a ticket
7. **No** opens the ticket form to create a ticket

### Automatic Triage

Every created ticket is automatically triaged on persistence:
- **Type**: Question, Complaint, Claim, Suggestion, Other
- **Priority**: Low, Medium, High, Critical
- **Sentiment**: Positive, Neutral, Negative
- **Summary**: AI-generated summary

If the AI service is unavailable, the ticket is still created with safe defaults (`Other` / `Medium` / `Neutral`). A manual `POST /api/v1/tickets/{id}/triage` endpoint re-runs triage at any time.

### RAG Prompt Design

**Chat Response Prompt:**
The system prompt instructs the AI to:
- Use only the provided knowledge base context
- Be concise and helpful
- Acknowledge limitations when context is insufficient
- Offer to create a support ticket when needed
- Maintain a professional, polite tone

**Triage Classification Prompt:**
The system prompt instructs the AI to:
- Analyze ticket descriptions
- Return structured JSON with type, priority, sentiment, and summary
- Use temperature 0.2 for consistent classification

### Similarity Threshold

The `RAG_SIMILARITY_THRESHOLD` environment variable controls the minimum cosine similarity score (0.0-1.0) for knowledge base results to be included in the RAG context. Default is `0.7`. Results below this threshold are filtered out to ensure only relevant context is used.

The HNSW vector index on the `KnowledgeArticles.Embedding` column enables efficient approximate nearest neighbor search with cosine distance, optimized for multi-tenant workloads.

## Security

- Passwords are hashed with **PBKDF2 (SHA-256)**, 100 000 iterations, per-user random salt ([`AuthService.cs`](src/PQRSPlatform.Application/Services/AuthService.cs))
- JWT tokens are signed with the configured secret and validated against `Jwt:Issuer` / `Jwt:Audience`
- The OpenAI API key is sent as a `Bearer` header only when configured, and never exposed in responses
- Tenant isolation is enforced in repositories/services and in the SignalR hub (group joined from the JWT claim only)

## Testing

```bash
dotnet test
```

Unit tests cover authentication and PBKDF2 hashing, JWT issuer/audience validation, RAG similarity threshold filtering, automatic triage (including provider-failure fallback), tenant isolation, ticket filters and deflection metrics. Manual fakes are used instead of mocking frameworks.

## License

Technical assessment project.
