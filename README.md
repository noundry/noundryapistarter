# NoundryAPIStarter

A production-ready ASP.NET Core minimal API starter template built with .NET 10.0, PostgreSQL, and the Noundry tooling suite.

## Features

- **API Key Authentication** - Simple middleware-based API key protection
- **PostgreSQL Database** - Tuxedo ORM with Bowtie schema migrations
- **Minimal API Pattern** - Modern .NET 10.0 endpoint routing
- **Scalar API Docs** - Interactive API documentation (Saturn theme)
- **Rate Limiting** - Token bucket rate limiting per API key / IP
- **Security Headers** - HSTS, X-Content-Type-Options, X-Frame-Options, CSP
- **Health Checks** - `/health` endpoint for orchestrator probes
- **Structured Logging** - Serilog with console sink
- **Response Compression** - Gzip/Brotli for HTTPS responses
- **CORS** - Configurable cross-origin policy

## Quick Start

```bash
# 1. Clone the repository
git clone https://github.com/noundry/noundryapistarter.git
cd noundryapistarter

# 2. Start PostgreSQL (Docker)
docker run -d \
  --name noundryapi-db \
  -e POSTGRES_DB=noundrystarter \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  postgres:16

# 3. Run the application
cd src/NoundryAPIStarter.Api
dotnet run

# 4. Open API documentation
# Navigate to: http://localhost:5000/scalar/v1
```

The default `appsettings.Development.json` connects to `localhost:5432` with `postgres/postgres` credentials.

## Noundry Packages

All packages are available on [nuget.org](https://www.nuget.org/profiles/Noundry):

| Package | Description |
|---------|-------------|
| [Noundry.Tuxedo](https://www.nuget.org/packages/Noundry.Tuxedo) | High-performance Dapper-based ORM |
| [Noundry.Tuxedo.Bowtie](https://www.nuget.org/packages/Noundry.Tuxedo.Bowtie) | Code-first database schema migrations |
| [Noundry.Tuxedo.Exceptions](https://www.nuget.org/packages/Noundry.Tuxedo.Exceptions) | Typed database exception translation |
| [Noundry.Guardian](https://www.nuget.org/packages/Noundry.Guardian) | Guard clauses and input validation |
| [Noundry.Assertive](https://www.nuget.org/packages/Noundry.Assertive) | Fluent assertion library |
| [Noundry.Authnz](https://www.nuget.org/packages/Noundry.Authnz) | OAuth 2.0 authentication (ready to enable) |
| [Noundry.Sanquhar](https://www.nuget.org/packages/Noundry.Sanquhar) | Email with Razor templates (ready to enable) |
| [Noundry.RazorHelpers](https://www.nuget.org/packages/Noundry.RazorHelpers) | Server-side HTML rendering utilities |

## API Endpoints

### Users (`/api/v1/users`)

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/users` | List users (paginated) |
| GET | `/api/v1/users/{id}` | Get user by ID |
| POST | `/api/v1/users` | Create user |
| PUT | `/api/v1/users/{id}` | Update user |
| DELETE | `/api/v1/users/{id}` | Soft-delete user |

### Infrastructure

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/health` | Health check |
| GET | `/scalar/v1` | API documentation |
| GET | `/` | Redirects to Scalar docs |

All `/api/*` endpoints require an `X-Api-Key` header when `API_KEY` environment variable or `ApiKey` config is set.

## Project Structure

```
NoundryAPIStarter/
├── src/
│   ├── NoundryAPIStarter.Api/
│   │   ├── Endpoints/           # Minimal API endpoint handlers
│   │   ├── Middleware/          # API key authentication middleware
│   │   ├── EmailTemplates/      # Sanquhar Razor email templates
│   │   ├── Program.cs           # Application entry point
│   │   ├── appsettings.json     # Production configuration
│   │   └── appsettings.Development.json
│   └── NoundryAPIStarter.Core/
│       ├── Models/              # Entity models with Bowtie attributes
│       ├── DTOs/                # Request/Response records
│       ├── Interfaces/          # Service contracts
│       └── Services/            # Business logic
├── docs/                        # Documentation
├── Dockerfile                   # Multi-stage Docker build
├── railway.json                 # Railway deployment config
└── README.md
```

## Configuration

### Environment Variables

| Variable | Description | Required |
|----------|-------------|----------|
| `DATABASE_CONNECTION_STRING` | PostgreSQL connection string | Yes (or `DATABASE_URL` or `ConnectionStrings:DefaultConnection`) |
| `API_KEY` | API key for endpoint authentication | No (unauthenticated if unset) |
| `FORCE_MIGRATIONS` | Force Bowtie migrations in production | No |

### Enabling Optional Features

**Email (Sanquhar)** - Uncomment in `Program.cs`:
```csharp
builder.Services.AddSanquhar(builder.Configuration);
```

**OAuth (Authnz)** - Uncomment in `Program.cs`:
```csharp
builder.Services.AddNoundryOAuth(builder.Configuration);
```

## Deployment

### Docker

```bash
docker build -t noundryapistarter .
docker run -p 8080:8080 \
  -e DATABASE_CONNECTION_STRING="Host=db;Port=5432;Database=noundrystarter;Username=postgres;Password=secret" \
  -e API_KEY="your-api-key" \
  noundryapistarter
```

### Railway

The project includes `railway.json` with health check configuration. Deploy with:

```bash
railway up
```

## License

MIT License - See [LICENSE](LICENSE) file for details.

---

Built with [Noundry](https://noundry.com)
