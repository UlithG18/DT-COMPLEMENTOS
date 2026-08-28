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
| `JWT_EXPIRATION_HOURS` | JWT token expiration | `24` |
| `OPENAI_API_KEY` | OpenAI API key | - |
| `OPENAI_MODEL` | OpenAI model for chat | `gpt-4o-mini` |
| `OPENAI_EMBEDDING_MODEL` | OpenAI embedding model | `text-embedding-3-small` |
| `CORS_ORIGINS` | Allowed origins (comma-separated) | `*` |
| `RAG_SIMILARITY_THRESHOLD` | Minimum cosine similarity for RAG results (0.0-1.0) | `0.7` |
| `OPENAI_CHAT_MODEL` | Model for RAG responses | `gpt-4o-mini` |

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

## Database

PostgreSQL with pgvector extension for vector similarity search. Uses a **Database First** approach with a SQL initialization script.

### Schema

The database schema is defined in `database/init.sql` and runs automatically when the PostgreSQL container starts for the first time.

### Entities

- **Tenant** - Multi-tenant organization
- **User** - Agents and admins within a tenant
- **Ticket** - PQRS tickets with type, priority, status, sentiment
- **KnowledgeArticle** - Articles with vector embeddings for RAG
- **TicketResponse** - Ticket response messages

### Initialization

The SQL script:
1. Enables the `vector` extension
2. Creates custom ENUM types
3. Creates all tables with proper constraints
4. Creates B-Tree and HNSW vector indexes
5. Seeds a demo tenant and admin user

### Modifying the Schema

1. Edit `database/init.sql`
2. Remove the PostgreSQL volume (`docker-compose down -v`)
3. Restart (`docker-compose up -d`)

## API Endpoints

### Public (Widget)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/widget/chat` | RAG-powered chat |
| POST | `/api/widget/ticket` | Create ticket from widget |

Widget authenticates via `X-Tenant-Id` header or `apikey` query parameter.

### Protected (JWT Required)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/login` | Login and get JWT |
| POST | `/api/auth/register` | Register new user |
| GET | `/api/tickets` | List tickets (tenant-scoped) |
| GET | `/api/tickets/{id}` | Get ticket by ID |
| POST | `/api/tickets` | Create ticket |
| PUT | `/api/tickets/{id}/status` | Update ticket status |
| POST | `/api/tickets/{id}/triage` | AI-powered ticket triage |
| GET | `/api/knowledge` | List knowledge articles |
| GET | `/api/knowledge/{id}` | Get article by ID |
| POST | `/api/knowledge` | Create article |
| PUT | `/api/knowledge/{id}` | Update article |
| DELETE | `/api/knowledge/{id}` | Delete article |
| POST | `/api/knowledge/search` | Vector similarity search |

### SignalR

| Hub | URL | Description |
|-----|-----|-------------|
| TicketHub | `/hubs/tickets` | Real-time ticket notifications |

## Widget Integration

Embed the widget in any website with a single script tag:

```html
<script
  src="http://localhost:5000/widget/pqrswidget.js"
  data-tenant-id="YOUR_TENANT_ID"
  data-api-url="http://localhost:5000">
</script>
```

### Widget Features

- **Phase 1 (Chat)**: User asks questions, AI responds from knowledge base
- **Phase 2 (Ticket)**: Automatic ticket creation for complaints/claims
- **Shadow DOM**: Complete style isolation from host page
- **Responsive**: Works on desktop and mobile
- **States**: Loading, success, error handling

## Multi-Tenant Isolation

Every database query is filtered by `TenantId`. The tenant is resolved from:

1. **Authenticated endpoints**: JWT `tenant_id` claim
2. **Widget endpoints**: `X-Tenant-Id` header or `apikey` query parameter

Global query filters in EF Core ensure tenant isolation at the database level.

## AI / RAG Flow

1. User sends message via widget
2. Message is embedded using OpenAI embeddings API
3. Knowledge base is searched using pgvector cosine similarity
4. Relevant articles are used as context for OpenAI chat
5. AI generates response grounded in tenant data
6. If complaint/claim detected, ticket is auto-created

### Ticket Triage

The triage system classifies tickets into:
- **Type**: Question, Complaint, Claim, Suggestion, Other
- **Priority**: Low, Medium, High, Critical
- **Sentiment**: Positive, Neutral, Negative
- **Summary**: AI-generated summary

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

## License

Technical assessment project.
