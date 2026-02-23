# Getting Started with NoundryAPIStarter

A comprehensive guide to understanding, running, and extending the NoundryAPIStarter template.

---

## Table of Contents

1. [Prerequisites](#prerequisites)
2. [Quick Start](#quick-start)
3. [Solution Structure](#solution-structure)
4. [Architecture Overview](#architecture-overview)
5. [Using the ND CLI](#using-the-nd-cli)
6. [Adding New Features](#adding-new-features)
7. [Understanding the Code](#understanding-the-code)
8. [API Documentation with Scalar](#api-documentation-with-scalar)
9. [Testing](#testing)
10. [Next Steps](#next-steps)

---

## Prerequisites

Before you begin, ensure you have the following installed:

| Tool | Version | Download |
|------|---------|----------|
| .NET SDK | 10.0+ | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0) |
| PostgreSQL | 14+ | [postgresql.org](https://www.postgresql.org/download/) |
| Noundry CLI | Latest | `dotnet tool install -g Noundry.Cli` |

### Verify Installation

```bash
# Check .NET version
dotnet --version
# Expected: 10.0.x

# Check ND CLI
nd --version
# Expected: Noundry CLI x.x.x
```

---

## Quick Start

### Step 1: Clone and Navigate

```bash
git clone https://github.com/noundry/NoundryAPIStarter.git
cd NoundryAPIStarter
```

### Step 2: Set Up the Database

**Option A: Docker (Recommended)**
```bash
docker run -d \
  --name noundryapi-db \
  -e POSTGRES_DB=noundryapistarter \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres123 \
  -p 5432:5432 \
  postgres:16
```

**Option B: Existing PostgreSQL**
```sql
CREATE DATABASE noundryapistarter;
```

### Step 3: Configure Environment

```bash
cd src/NoundryAPIStarter.Api
cp .env.example .env
```

Edit `.env` with your settings:
```env
DATABASE_CONNECTION_STRING=Host=localhost;Port=5432;Database=noundryapistarter;Username=postgres;Password=postgres123
JWT_SECRET=your-super-secret-jwt-key-at-least-32-characters-long
```

### Step 4: Run the Application

```bash
dotnet run
```

### Step 5: Access the API

- **API Documentation**: https://localhost:5001/scalar/v1
- **Health Check**: https://localhost:5001/api/health

### Step 6: Test Authentication

```bash
# Login
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@noundry.app","password":"Admin123!"}'

# Response includes accessToken and refreshToken
```

---

## Solution Structure

```
NoundryAPIStarter/
│
├── NoundryAPIStarter.sln           # Visual Studio solution file
├── global.json                      # .NET SDK version pin (10.0.x)
├── nuget.config                     # NuGet package sources
├── noundry.json                     # Noundry Engine configuration
├── README.md                        # Project overview
│
├── docs/                            # Documentation
│   ├── GETTING-STARTED.md          # This file
│   ├── ARCHITECTURE.md             # Technical architecture
│   ├── ADDING-FEATURES.md          # Extending the API
│   ├── ND-CLI-COMMANDS.md          # CLI reference
│   └── DEPLOYMENT.md               # Deployment guide
│
├── src/
│   └── NoundryAPIStarter.Api/       # Main API application
│       │
│       ├── NoundryAPIStarter.Api.csproj  # Project file
│       ├── Program.cs                     # Application entry point
│       │
│       ├── appsettings.json              # Base configuration
│       ├── appsettings.Development.json  # Dev settings
│       ├── .env.example                  # Environment template
│       │
│       ├── Configuration/                # Settings classes
│       │   └── JwtSettings.cs           # JWT configuration
│       │
│       ├── Models/                       # Entity models
│       │   ├── User.cs                  # User entity
│       │   ├── RefreshToken.cs          # JWT refresh tokens
│       │   └── AuditLog.cs              # Audit trail
│       │
│       ├── DTOs/                         # Data Transfer Objects
│       │   ├── ApiResponse.cs           # Standard response wrapper
│       │   ├── Auth/                    # Authentication DTOs
│       │   │   ├── LoginRequest.cs
│       │   │   ├── LoginResponse.cs
│       │   │   ├── RegisterRequest.cs
│       │   │   └── RefreshTokenRequest.cs
│       │   └── User/                    # User DTOs
│       │       ├── UserDto.cs
│       │       ├── CreateUserRequest.cs
│       │       └── UpdateUserRequest.cs
│       │
│       ├── Services/                     # Business logic layer
│       │   ├── IUserService.cs          # User operations interface
│       │   ├── UserService.cs           # User operations
│       │   ├── IAuthService.cs          # Auth interface
│       │   ├── AuthService.cs           # JWT authentication
│       │   ├── IAuditService.cs         # Audit interface
│       │   ├── AuditService.cs          # Audit logging
│       │   └── DatabaseSeeder.cs        # Data seeding
│       │
│       ├── Endpoints/                    # Minimal API endpoints
│       │   ├── AuthEndpoints.cs         # /api/auth/*
│       │   ├── UsersEndpoints.cs        # /api/users/*
│       │   └── HealthEndpoints.cs       # /api/health/*
│       │
│       └── Extensions/                   # Service extensions
│           └── ServiceCollectionExtensions.cs
│
└── tests/
    └── NoundryAPIStarter.Tests/         # Unit tests
        ├── NoundryAPIStarter.Tests.csproj
        └── Services/
            └── UserServiceTests.cs
```

---

## Architecture Overview

### Layer Diagram

```
┌─────────────────────────────────────────────────────────────────────────┐
│                              API LAYER                                   │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │                    Minimal API Endpoints                         │   │
│  │  • AuthEndpoints: Login, Register, Refresh, Logout, Me          │   │
│  │  • UsersEndpoints: CRUD operations                               │   │
│  │  • HealthEndpoints: Liveness, Readiness                         │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                           BUSINESS LOGIC                                 │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │                    Services (IXxxService)                        │   │
│  │  • UserService: User management, password hashing                │   │
│  │  • AuthService: JWT generation, refresh token rotation           │   │
│  │  • AuditService: Action logging                                  │   │
│  │  • Uses Noundry.Guardian for validation                          │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                            DATA ACCESS                                   │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │                Noundry.Tuxedo (QueryBuilder)                     │   │
│  │  • Type-safe SQL query building                                  │   │
│  │  • LINQ-like syntax for filtering, sorting, paging               │   │
│  │  • Async operations with IDbConnection                           │   │
│  └─────────────────────────────────────────────────────────────────┘   │
│                                    │                                     │
│                                    ▼                                     │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │                    Models (Entity Classes)                       │   │
│  │  • Bowtie attributes: [Table], [Column], [Index]                │   │
│  │  • Auto-migration on startup                                     │   │
│  │  • [Computed] properties for derived values                      │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                             DATABASE                                     │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │                        PostgreSQL                                │   │
│  │  • Tables: users, refresh_tokens, audit_logs                    │   │
│  │  • Indexes auto-created from [Index] attributes                  │   │
│  │  • Connection via Npgsql + ExceptionTranslatingDbConnection     │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────┘
```

### Request Flow

```
HTTP Request
       │
       ▼
┌──────────────────┐
│   Kestrel Web    │  HTTPS on port 5001
│     Server       │
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│    Middleware    │
│  Pipeline:       │
│  • Security Hdrs │  X-Frame-Options, CSP, etc.
│  • CORS          │  Cross-origin policy
│  • Rate Limiting │  100 req/min per IP
│  • Auth          │  JWT Bearer validation
│  • Serilog       │  Request logging
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  Minimal API     │
│  Endpoint        │
│  (RouteBuilder)  │
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│    Service       │  Business logic
│  (injected via   │
│   DI container)  │
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│  QueryBuilder    │  SQL generation
│  (Tuxedo ORM)    │
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│   PostgreSQL     │  Data persistence
└──────────────────┘
```

---

## Using the ND CLI

The Noundry CLI (`nd`) accelerates development by scaffolding code.

### Install the CLI

```bash
# Install globally
dotnet tool install -g Noundry.Cli

# Update to latest
dotnet tool update -g Noundry.Cli

# Verify installation
nd --version
```

### Key Commands

| Command | Description |
|---------|-------------|
| `nd new entity` | Generate a new entity/model |
| `nd new service` | Generate a service (interface + implementation) |
| `nd new endpoint` | Generate minimal API endpoints |
| `nd dn build` | Build the solution |
| `nd dn run` | Run the application |
| `nd dn test` | Run tests |
| `nd db migrate` | Apply database migrations |

### Example Workflow

```bash
# Generate a new entity
nd new entity Product --fields "Name:string,Price:decimal,IsActive:bool"

# Generate a service for the entity
nd new service ProductService --entity Product

# Generate API endpoints
nd new endpoint Products --entity Product

# Run to apply migrations
nd dn run
```

---

## Adding New Features

### Manual Approach

See [ADDING-FEATURES.md](ADDING-FEATURES.md) for detailed instructions on:
- Adding a new entity model
- Creating a service
- Building minimal API endpoints
- Registering services in DI

### Using ND CLI

See [ND-CLI-COMMANDS.md](ND-CLI-COMMANDS.md) for:
- `nd new entity` - Generate entities
- `nd new service` - Generate services
- `nd new endpoint` - Generate endpoints

---

## Understanding the Code

### Entity Attributes

```csharp
[Table("products")]
public class Product
{
    [ExplicitKey]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("name", MaxLength = 255)]
    [Index("IX_Products_Name")]
    public string Name { get; set; } = string.Empty;

    [Column("price", Precision = 18, Scale = 2)]
    public decimal Price { get; set; }

    [Column("is_active")]
    [DefaultValue(true)]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    [DefaultValue("CURRENT_TIMESTAMP", IsRawSql = true)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Computed]
    public string DisplayName => $"{Name} (${Price:F2})";
}
```

### Service Pattern

```csharp
public class ProductService : IProductService
{
    private readonly IDbConnection _connection;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IDbConnection connection, ILogger<ProductService> logger)
    {
        _connection = Guard.Against.Null(connection);
        _logger = Guard.Against.Null(logger);
    }

    public async Task<Product?> GetByIdAsync(Guid id)
    {
        return await new QueryBuilder<Product>()
            .SelectAll()
            .Where(p => p.Id == id)
            .SingleOrDefaultAsync(_connection);
    }

    public async Task<IEnumerable<Product>> SearchAsync(string? query, int page, int pageSize)
    {
        var builder = new QueryBuilder<Product>()
            .SelectAll()
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(query))
        {
            builder = builder.And(p => p.Name.Contains(query));
        }

        return await builder
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(_connection);
    }
}
```

### Minimal API Endpoints

```csharp
public static class ProductsEndpoints
{
    public static RouteGroupBuilder MapProductsEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetAllProducts)
            .WithName("GetAllProducts")
            .WithSummary("Get all products")
            .Produces<PagedApiResponse<ProductDto>>(StatusCodes.Status200OK)
            .RequireAuthorization();

        group.MapGet("/{id:guid}", GetProductById)
            .WithName("GetProductById")
            .Produces<ApiResponse<ProductDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        // ... more endpoints

        return group;
    }

    private static async Task<IResult> GetAllProducts(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        IProductService productService)
    {
        var products = await productService.SearchAsync(query, page, pageSize);
        var totalCount = await productService.GetTotalCountAsync(query);

        return Results.Ok(products.ToPagedSuccess(page, pageSize, totalCount));
    }
}
```

---

## API Documentation with Scalar

NoundryAPIStarter uses **Scalar** for API documentation instead of Swagger.

### Accessing Documentation

Navigate to: `https://localhost:5001/scalar/v1`

### Features

- **Beautiful UI** - Modern, responsive design
- **Try It Out** - Interactive request builder
- **Code Samples** - Copy-paste examples in multiple languages
- **Authentication** - JWT token input for protected endpoints

### Customization

In `Program.cs`:
```csharp
app.MapScalarApiReference(options =>
{
    options
        .WithTitle("NoundryAPIStarter")
        .WithTheme(ScalarTheme.Saturn)
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});
```

---

## Testing

### Running Tests

```bash
cd tests/NoundryAPIStarter.Tests
dotnet test
```

### Test Patterns

```csharp
[TestFixture]
public class UserServiceTests
{
    [Test]
    public void User_ShouldHaveValidDefaults()
    {
        var user = new User();

        user.Role.Assert()
            .IsEqualTo("User", "Default role should be 'User'");

        user.IsActive.Assert()
            .IsTrue("Default user should be active");
    }
}
```

### Testing with Coverage

```bash
dotnet test --collect:"XPlat Code Coverage"
```

---

## Next Steps

### Recommended Learning Path

1. **Explore the existing code**
   - Read through `AuthService.cs` to understand JWT handling
   - Examine `UsersEndpoints.cs` for minimal API patterns
   - Study `Program.cs` for configuration

2. **Add a simple entity**
   - Create a `Product` model with Bowtie attributes
   - Implement `ProductService`
   - Create `ProductsEndpoints`

3. **Build a complete feature**
   - Use `nd new entity` to scaffold
   - Add validation with Guardian
   - Include audit logging

4. **Configure OAuth (Optional)**
   - Add Google/GitHub/Microsoft login
   - See [Noundry.Authnz documentation](https://docs.noundry.dev/authnz)

5. **Deploy your application**
   - Review [DEPLOYMENT.md](DEPLOYMENT.md)
   - Set up environment variables
   - Configure HTTPS

---

## Quick Reference Card

### Common ND CLI Commands

```bash
# Create new entity
nd new entity [Name] --fields "[Field:Type,...]"

# Create new service
nd new service [Name]Service --entity [EntityName]

# Create new endpoint
nd new endpoint [Name] --entity [EntityName]

# Build & Run
nd dn build
nd dn run

# Database
nd db migrate
nd db seed
```

### Entity Field Types

| Type | C# Type | PostgreSQL |
|------|---------|------------|
| `string` | `string` | `VARCHAR` |
| `string?` | `string?` | `VARCHAR NULL` |
| `int` | `int` | `INTEGER` |
| `long` | `long` | `BIGINT` |
| `decimal` | `decimal` | `DECIMAL` |
| `bool` | `bool` | `BOOLEAN` |
| `DateTime` | `DateTime` | `TIMESTAMP` |
| `Guid` | `Guid` | `UUID` |
| `Guid?` | `Guid?` | `UUID NULL` |

### Demo Accounts

| Email | Password | Role |
|-------|----------|------|
| admin@noundry.app | Admin123! | Admin |
| user@noundry.app | User123! | User |
| manager@noundry.app | Manager123! | Manager |

### API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/login` | Login |
| POST | `/api/auth/register` | Register |
| POST | `/api/auth/refresh` | Refresh token |
| GET | `/api/auth/me` | Current user |
| GET | `/api/users` | List users (Admin) |
| GET | `/api/users/{id}` | Get user |
| POST | `/api/users` | Create user (Admin) |
| PUT | `/api/users/{id}` | Update user |
| DELETE | `/api/users/{id}` | Delete user (Admin) |
| GET | `/api/health` | Health check |
