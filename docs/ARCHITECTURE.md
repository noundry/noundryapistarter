# NoundryAPIStarter Architecture

Technical architecture and design decisions.

---

## Overview

NoundryAPIStarter is a production-ready ASP.NET Core Web API template built with:

- **.NET 10.0** with Minimal APIs
- **PostgreSQL** database with Tuxedo ORM
- **API Key Authentication** via middleware
- **Scalar** for API documentation

---

## Solution Structure

```
NoundryAPIStarter/
├── src/
│   ├── NoundryAPIStarter.Api/         # API project
│   │   ├── Endpoints/                  # Minimal API handlers
│   │   ├── Middleware/                 # API key middleware
│   │   ├── EmailTemplates/            # Sanquhar Razor templates
│   │   └── Program.cs                 # Entry point
│   └── NoundryAPIStarter.Core/        # Business logic project
│       ├── Models/                     # Entity models
│       ├── DTOs/                       # Request/Response records
│       ├── Interfaces/                 # Service contracts
│       └── Services/                   # Service implementations
├── Dockerfile                          # Multi-stage Docker build
└── railway.json                        # Railway deployment config
```

---

## Key Components

### 1. Minimal API Pattern

Endpoint groups using RouteBuilder:

```csharp
app.MapGroup("/api/v1/users")
    .WithTags("Users")
    .RequireRateLimiting("api")
    .MapUserEndpoints();
```

Endpoints are defined as static methods in extension classes:

```csharp
public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder group)
{
    group.MapGet("/", GetAll)
        .WithName("GetUsers")
        .Produces<PagedApiResponse<UserSummaryDto>>();
    // ...
    return group;
}
```

### 2. Two-Project Architecture

- **Api** - HTTP layer (endpoints, middleware, Program.cs)
- **Core** - Business logic (models, services, interfaces, DTOs)

Services are registered via DI in Program.cs:
```csharp
builder.Services.AddScoped<IUserService, UserService>();
```

### 3. Tuxedo ORM

Dapper-based ORM with CRUD extensions:

```csharp
// Get by ID
var user = await db.GetAsync<User>(id);

// Query with SQL
var users = await db.QueryAsync<User>(
    "SELECT * FROM users WHERE is_active = true LIMIT @PageSize OFFSET @Offset",
    new { PageSize = pageSize, Offset = offset });

// Insert
await db.InsertAsync(user);

// Update
await db.UpdateAsync(user);
```

Database registration uses Tuxedo DI:
```csharp
TuxedoDI.AddTuxedoPostgres(builder.Services, connectionString);
```

### 4. Bowtie Migrations

Schema defined via model attributes, auto-migrated on startup:

```csharp
[Table("users")]
[TableOrder(1)]
public class User
{
    [ExplicitKey]
    [Column("id")]
    [DefaultValue("gen_random_uuid()", IsRawSql = true)]
    public Guid Id { get; set; }

    [Column("email", MaxLength = 255)]
    [Index("ix_users_email", IsUnique = true)]
    public string Email { get; set; }

    [Computed]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
```

### 5. Guardian Validation

Guard clauses in services for input validation:

```csharp
public async Task<User?> GetByIdAsync(Guid id)
{
    Guard.Against.DefaultStruct(id);
    return await db.GetAsync<User>(id);
}
```

---

## Request Flow

```
HTTP Request
       │
       ▼
┌──────────────────┐
│  Security Headers│  X-Frame-Options, HSTS, etc.
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Serilog         │  Request logging
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  CORS            │  Cross-origin policy
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Rate Limiting   │  100 req/min per API key
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  API Key Auth    │  X-Api-Key header validation
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Endpoint        │  Minimal API handler
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Service         │  Business logic + Guardian
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Tuxedo ORM      │  SQL via IDbConnection
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  PostgreSQL      │  Data persistence
└──────────────────┘
```

---

## Security

### API Key Authentication

Middleware-based (`ApiKeyMiddleware`):
- Reads `X-Api-Key` header
- Validates against `API_KEY` env var or `ApiKey` config
- Exempt paths: `/`, `/health`, `/scalar/*`, `/openapi/*`
- 401 if missing, 403 if invalid
- If no key is configured, all requests pass through

### Rate Limiting

Token bucket per API key / IP:

| Policy | Limit | Scope |
|--------|-------|-------|
| `api` | 100/min | Per API key or IP |

### Security Headers

All responses include:
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `X-XSS-Protection: 1; mode=block`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Permissions-Policy: camera=(), microphone=(), geolocation=()`
- `Strict-Transport-Security` (non-localhost only)

### Password Security

- BCrypt hashing via BCrypt.Net-Next
- Stored as hash only (never plain text)

---

## Database

### Tables

| Table | Description |
|-------|-------------|
| `users` | User accounts |

### Indexes

Created automatically from `[Index]` attributes:
- `ix_users_email` (unique)

---

## Configuration

### Layers

1. `appsettings.json` - Base configuration
2. `appsettings.{Environment}.json` - Environment overrides
3. Environment variables - Production secrets

### Key Settings

| Setting | Description |
|---------|-------------|
| `ConnectionStrings:DefaultConnection` | Database connection |
| `ApiKey` | API key for authentication |
| `Cors:AllowedOrigins` | Allowed CORS origins |
| `Sanquhar:*` | Email configuration |

---

## Extensibility

### Adding a New Feature

1. Create entity in `Core/Models/` with Bowtie attributes
2. Create DTOs in `Core/DTOs/`
3. Create service interface in `Core/Interfaces/`
4. Create service implementation in `Core/Services/`
5. Create endpoints in `Api/Endpoints/`
6. Register in `Program.cs`
