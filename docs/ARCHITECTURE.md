# NoundryAPIStarter Architecture

This document describes the technical architecture and design decisions in NoundryAPIStarter.

---

## Overview

NoundryAPIStarter is a production-ready ASP.NET Core Web API template built with:

- **.NET 10.0** with Minimal APIs
- **PostgreSQL** database with Tuxedo ORM
- **JWT Authentication** with refresh token rotation
- **Scalar** for API documentation

---

## Solution Structure

```
NoundryAPIStarter/
├── src/NoundryAPIStarter.Api/      # Main API project
│   ├── Configuration/               # Settings classes
│   ├── DTOs/                        # Request/Response objects
│   ├── Endpoints/                   # Minimal API handlers
│   ├── Extensions/                  # DI extensions
│   ├── Models/                      # Entity models
│   ├── Services/                    # Business logic
│   └── Program.cs                   # Entry point
└── tests/NoundryAPIStarter.Tests/   # Unit tests
```

---

## Key Components

### 1. Minimal API Pattern

Instead of controllers, we use RouteBuilder groups:

```csharp
// Program.cs
app.MapGroup("/api/auth")
    .WithTags("Authentication")
    .MapAuthEndpoints();

// AuthEndpoints.cs
public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder group)
{
    group.MapPost("/login", Login)
        .WithName("Login")
        .Produces<ApiResponse<LoginResponse>>(StatusCodes.Status200OK)
        .AllowAnonymous();

    // More endpoints...
    return group;
}
```

**Benefits:**
- Cleaner code organization
- Better IntelliSense and discoverability
- Native OpenAPI support
- No controller inheritance overhead

### 2. Service Layer

All business logic resides in services:

```
IUserService → UserService
IAuthService → AuthService
IAuditService → AuditService
```

**Pattern:**
- Interface-based for testability
- Constructor injection with Guard validation
- Async operations throughout
- QueryBuilder for database access

### 3. Tuxedo ORM

High-performance Dapper-based ORM with LINQ-like syntax:

```csharp
var users = await new QueryBuilder<User>()
    .SelectAll()
    .Where(u => u.IsActive)
    .And(u => u.Role == "Admin")
    .OrderByDescending(u => u.CreatedAt)
    .Skip(0).Take(10)
    .ToListAsync(_connection);
```

**Features:**
- Type-safe query building
- Automatic parameter binding
- No SQL injection vulnerabilities
- Snake_case to PascalCase mapping

### 4. Bowtie Migrations

Schema defined via attributes, auto-migrated on startup:

```csharp
[Table("users")]
public class User
{
    [ExplicitKey]
    [Column("id")]
    public Guid Id { get; set; }

    [Column("email", MaxLength = 255)]
    [Index("IX_Users_Email", IsUnique = true)]
    public string Email { get; set; }
}
```

### 5. JWT Authentication

Access tokens + refresh token rotation:

```
Login → Access Token (15 min) + Refresh Token (7 days)
    ↓
Use Access Token for API calls
    ↓
When expired, use Refresh Token to get new pair
    ↓
Old Refresh Token is revoked (rotation)
```

---

## Request Flow

```
HTTP Request
       │
       ▼
┌──────────────────┐
│  Security Hdrs   │  X-Frame-Options, CSP, etc.
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  CORS            │  Cross-origin policy
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Rate Limiting   │  100/200 req per minute
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  JWT Auth        │  Bearer token validation
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Serilog         │  Request logging
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Route Matching  │  /api/users/{id}
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Endpoint        │  Handler method
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Service         │  Business logic
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  QueryBuilder    │  SQL generation
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  PostgreSQL      │  Data persistence
└──────────────────┘
```

---

## Security

### Rate Limiting

| Policy | Limit | Use Case |
|--------|-------|----------|
| `auth` | 10/min | Login, Register |
| `standard` | 100/min | Regular endpoints |
| Global | 200/min | Per IP fallback |

### Headers

All responses include:
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `X-XSS-Protection: 1; mode=block`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Content-Security-Policy: default-src 'self'`

### Password Security

- BCrypt hashing with salt
- Minimum 8 characters enforced
- Stored as hash only (never plain text)

---

## Database

### Tables

| Table | Description |
|-------|-------------|
| `users` | User accounts |
| `refresh_tokens` | JWT refresh tokens |
| `audit_logs` | Action audit trail |

### Indexes

Created automatically from `[Index]` attributes:
- `IX_Users_Email` (unique)
- `IX_RefreshTokens_Token` (unique)
- `IX_RefreshTokens_UserId`
- `IX_AuditLogs_Action`
- `IX_AuditLogs_CreatedAt`

---

## Configuration

### Layers

1. `appsettings.json` - Base configuration
2. `appsettings.{Environment}.json` - Environment overrides
3. `.env` file - Local secrets (DotEnvX)
4. Environment variables - Production secrets

### Key Settings

| Setting | Description |
|---------|-------------|
| `ConnectionStrings:DefaultConnection` | Database |
| `Jwt:Secret` | Token signing key |
| `Jwt:AccessTokenExpirationMinutes` | Token lifetime |
| `Cors:AllowedOrigins` | Allowed origins |

---

## Extensibility

### Adding a New Feature

1. Create entity in `Models/`
2. Create DTOs in `DTOs/`
3. Create service interface and implementation in `Services/`
4. Create endpoints in `Endpoints/`
5. Register in `Program.cs`

### Adding Middleware

Add before `app.Run()` in `Program.cs`:

```csharp
app.Use(async (context, next) =>
{
    // Custom logic
    await next();
});
```

### Adding Health Checks

```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString)
    .AddCheck<CustomHealthCheck>("custom");
```

---

## Testing

### Unit Tests

- NUnit framework
- Noundry.Assertive for fluent assertions
- Moq for mocking

### Coverage

```bash
dotnet test --collect:"XPlat Code Coverage"
```

---

## Deployment

### Environment Variables Required

| Variable | Description |
|----------|-------------|
| `DATABASE_CONNECTION_STRING` | PostgreSQL connection |
| `JWT_SECRET` | Token signing key (32+ chars) |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

### Health Endpoints

- `/api/health` - Full health check
- `/api/health/ready` - Kubernetes readiness
- `/api/health/live` - Kubernetes liveness
