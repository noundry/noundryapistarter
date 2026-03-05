# Getting Started with NoundryAPIStarter

---

## Prerequisites

| Tool | Version | Download |
|------|---------|----------|
| .NET SDK | 10.0+ | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0) |
| PostgreSQL | 14+ | [postgresql.org](https://www.postgresql.org/download/) or Docker |

---

## Quick Start

### Step 1: Clone and Navigate

```bash
git clone https://github.com/noundry/noundryapistarter.git
cd noundryapistarter
```

### Step 2: Set Up the Database

**Option A: Docker (Recommended)**
```bash
docker run -d \
  --name noundryapi-db \
  -e POSTGRES_DB=noundrystarter \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  postgres:16
```

**Option B: Existing PostgreSQL**
```sql
CREATE DATABASE noundrystarter;
```

### Step 3: Run the Application

```bash
cd src/NoundryAPIStarter.Api
dotnet run
```

The default `appsettings.Development.json` connects to `localhost:5432` with `postgres/postgres`.

### Step 4: Explore the API

- **API Docs**: http://localhost:5000/scalar/v1
- **Health Check**: http://localhost:5000/health

### Step 5: Test an Endpoint

```bash
# Create a user
curl -X POST http://localhost:5000/api/v1/users \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test123!","firstName":"Test","lastName":"User"}'

# List users
curl http://localhost:5000/api/v1/users
```

No API key is required in development unless you set the `ApiKey` config value.

---

## Solution Structure

```
NoundryAPIStarter/
├── NoundryAPIStarter.sln
├── global.json                         # .NET SDK version pin
├── nuget.config                        # NuGet sources (nuget.org)
├── Dockerfile                          # Multi-stage Docker build
├── railway.json                        # Railway deployment config
├── docs/                               # Documentation
│
├── src/NoundryAPIStarter.Api/          # API project
│   ├── Endpoints/
│   │   └── UserEndpoints.cs            # /api/v1/users
│   ├── Middleware/
│   │   └── ApiKeyMiddleware.cs         # X-Api-Key auth
│   ├── EmailTemplates/                 # Sanquhar Razor templates
│   ├── Program.cs                      # Entry point
│   ├── appsettings.json
│   └── appsettings.Development.json
│
└── src/NoundryAPIStarter.Core/         # Business logic project
    ├── Models/
    │   └── User.cs                     # User entity with Bowtie attributes
    ├── DTOs/
    │   ├── ApiResponse.cs              # Standard API response wrapper
    │   └── UserDtos.cs                 # User request/response records
    ├── Interfaces/
    │   └── IUserService.cs
    └── Services/
        └── UserService.cs              # User CRUD with Guardian validation
```

---

## Key Patterns

### Entity Models (Bowtie Attributes)

```csharp
[Table("users")]
[TableOrder(1)]
public class User
{
    [ExplicitKey]
    [Column("id")]
    [DefaultValue("gen_random_uuid()", IsRawSql = true)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("email", MaxLength = 255)]
    [Index("ix_users_email", IsUnique = true)]
    public string Email { get; set; } = string.Empty;

    [Computed]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
```

### Service Pattern (Guardian Validation)

```csharp
public class UserService(IDbConnection db, ILogger<UserService> logger) : IUserService
{
    public async Task<User?> GetByIdAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);
        return await db.GetAsync<User>(id);
    }
}
```

### Minimal API Endpoints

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

### API Response Wrapper

```csharp
// Success
return Results.Ok(MapToDto(user).ToSuccess());

// Error
return Results.NotFound(ApiResponseExtensions.ToError<object>("User not found."));

// Paged
return Results.Ok(dtos.ToPagedSuccess(page, pageSize, totalCount));
```

---

## API Documentation with Scalar

Navigate to `/scalar/v1` for interactive API docs with:
- Try-it-out request builder
- Code samples in multiple languages
- API key authentication input
- Saturn theme

---

## Next Steps

1. **Add a new entity** - See [ADDING-FEATURES.md](ADDING-FEATURES.md)
2. **Deploy to production** - See [DEPLOYMENT.md](DEPLOYMENT.md) or [RAILWAY.md](RAILWAY.md)
3. **Enable email** - Uncomment `AddSanquhar` in Program.cs
4. **Enable OAuth** - Uncomment `AddNoundryOAuth` in Program.cs

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/users` | List users (paginated) |
| GET | `/api/v1/users/{id}` | Get user by ID |
| POST | `/api/v1/users` | Create user |
| PUT | `/api/v1/users/{id}` | Update user |
| DELETE | `/api/v1/users/{id}` | Soft-delete user |
| GET | `/health` | Health check |
| GET | `/scalar/v1` | API documentation |
