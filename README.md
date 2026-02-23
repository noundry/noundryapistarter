# NoundryAPIStarter

A production-ready ASP.NET Core Web API starter template with Noundry tooling. Built with .NET 10.0, minimal APIs, JWT authentication, PostgreSQL, and comprehensive API documentation via Scalar.

## Features

- **JWT Authentication** - Access tokens with refresh token rotation
- **PostgreSQL Database** - Tuxedo ORM with Bowtie migrations
- **Minimal API Pattern** - Modern .NET 10.0 RouteBuilder endpoints
- **Scalar API Docs** - Beautiful, interactive API documentation
- **Rate Limiting** - Per-endpoint and global rate limits
- **Audit Logging** - Track user actions and system events
- **Role-Based Access** - Admin, Manager, User roles out of the box
- **Health Checks** - Kubernetes-ready liveness and readiness probes

## Quick Start (5 Minutes)

```bash
# 1. Clone the repository
git clone https://github.com/noundry/NoundryAPIStarter.git
cd NoundryAPIStarter

# 2. Start PostgreSQL (Docker)
docker run -d \
  --name noundryapi-db \
  -e POSTGRES_DB=noundryapistarter \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres123 \
  -p 5432:5432 \
  postgres:16

# 3. Configure environment
cd src/NoundryAPIStarter.Api
cp .env.example .env
# Edit .env with your database connection and JWT secret

# 4. Run the application
dotnet run

# 5. Open API documentation
# Navigate to: https://localhost:5001/scalar/v1
```

## Included Noundry Packages

| Package | Version | Description |
|---------|---------|-------------|
| Noundry.Guardian | 1.0.0 | Guard clauses and input validation |
| Noundry.DotEnvX | 1.0.0 | Environment configuration with encryption |
| Noundry.Sod | 2.0.0 | Core utilities |
| Noundry.Tuxedo | 0.6.0 | High-performance Dapper-based ORM |
| Noundry.Tuxedo.Bowtie | 0.2.4 | Database schema synchronization |
| Noundry.Tuxedo.Cufflink | 0.1.0 | Fake data generation for seeding |
| Noundry.Authnz | 1.1.0 | OAuth 2.0 authentication |
| Noundry.Sanquhar | 1.0.0 | Email with Razor templates |

## Demo Accounts

After seeding, these accounts are available:

| Email | Password | Role |
|-------|----------|------|
| admin@noundry.app | Admin123! | Admin |
| user@noundry.app | User123! | User |
| manager@noundry.app | Manager123! | Manager |

## API Endpoints

### Authentication (`/api/auth`)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/login` | Authenticate and get tokens |
| POST | `/api/auth/register` | Register new user |
| POST | `/api/auth/refresh` | Refresh access token |
| POST | `/api/auth/logout` | Logout and revoke token |
| GET | `/api/auth/me` | Get current user info |

### Users (`/api/users`)

| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| GET | `/api/users` | List users (paginated) | Admin |
| GET | `/api/users/{id}` | Get user by ID | User/Admin |
| POST | `/api/users` | Create user | Admin |
| PUT | `/api/users/{id}` | Update user | User/Admin |
| DELETE | `/api/users/{id}` | Delete user | Admin |
| PUT | `/api/users/{id}/password` | Change password | User |

### Health (`/api/health`)

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/health` | Full health check |
| GET | `/api/health/ready` | Readiness probe |
| GET | `/api/health/live` | Liveness probe |

## Project Structure

```
NoundryAPIStarter/
├── src/NoundryAPIStarter.Api/
│   ├── Configuration/       # Settings classes (JwtSettings)
│   ├── DTOs/               # Request/Response objects
│   │   ├── Auth/           # Authentication DTOs
│   │   └── User/           # User DTOs
│   ├── Endpoints/          # Minimal API endpoint handlers
│   ├── Extensions/         # Service collection extensions
│   ├── Models/             # Entity models with Bowtie attributes
│   ├── Services/           # Business logic (interface + implementation)
│   ├── Program.cs          # Application entry point
│   ├── appsettings.json    # Configuration
│   └── .env.example        # Environment template
├── tests/NoundryAPIStarter.Tests/
│   └── Services/           # Unit tests
├── docs/                   # Documentation
├── noundry.json           # Noundry Engine configuration
└── README.md
```

## Documentation

- [Getting Started](docs/GETTING-STARTED.md) - Detailed setup and first steps
- [ND CLI Commands](docs/ND-CLI-COMMANDS.md) - Using the Noundry CLI
- [Architecture](docs/ARCHITECTURE.md) - System design and patterns
- [Adding Features](docs/ADDING-FEATURES.md) - How to extend the API
- [Deployment](docs/DEPLOYMENT.md) - Production deployment guide

## Running Tests

```bash
cd tests/NoundryAPIStarter.Tests
dotnet test
```

## Tech Stack

- **.NET 10.0** - Latest .NET SDK
- **ASP.NET Core** - Minimal APIs
- **PostgreSQL** - Database
- **Noundry.Tuxedo** - ORM (Dapper-based)
- **Noundry.Bowtie** - Migrations
- **JWT Bearer** - Authentication
- **Scalar** - API documentation
- **Serilog** - Logging
- **NUnit** - Testing

## License

MIT License - See [LICENSE](LICENSE) file for details.

---

Built with [Noundry](https://noundry.com)
