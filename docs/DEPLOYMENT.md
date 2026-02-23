# Deployment Guide

This guide covers deploying NoundryAPIStarter to production environments.

---

## Quick Start (Noundry Engine)

The fastest way to deploy is using Noundry Engine:

```bash
# 1. Configure production environment
#    Edit src/NoundryAPIStarter.Api/.env.production with your values

# 2. Initialize your server (first time only)
ndng init --host your-server.com --key ~/.ssh/id_rsa --email you@email.com

# 3. Add PostgreSQL database
ndng database --type postgres --name noundryapi --user noundryapi_user
# Save the generated password!

# 4. Add your application
ndng add myapp.noundry.app --test --port 5000

# 5. Deploy
ndng deploy myapp.noundry.app
```

---

## Production Environment Setup

### Step 1: Configure `.env.production`

Before deploying, update `src/NoundryAPIStarter.Api/.env.production` with your production values:

```bash
# Required - Get from: ndng database --type postgres ...
DATABASE_CONNECTION_STRING=Host=localhost;Port=5432;Database=noundryapi;Username=noundryapi_user;Password=your_db_password

# Required - Generate a secure key (see below)
JWT_SECRET=your-32-character-minimum-secret-key
```

**Important:** The build will fail if `.env.production` contains `CHANGE_ME` placeholders.

### Step 2: Generate JWT Secret

```bash
# Linux/Mac
openssl rand -base64 32

# Windows PowerShell
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

### Environment Files Reference

| File | Purpose | Git |
|------|---------|-----|
| `.env.example` | Template for local development | Committed |
| `.env` | Local development values | Ignored |
| `.env.production` | Production values (deployed to Docker) | Ignored* |

*Consider using a secrets manager for production credentials.

---

## Prerequisites

- PostgreSQL 14+ database
- .NET 10.0 Runtime or SDK
- HTTPS certificate (Let's Encrypt or commercial)

---

## Build for Production

```bash
# Build release
dotnet publish -c Release -o ./publish

# Or with self-contained deployment
dotnet publish -c Release -o ./publish --self-contained -r linux-x64
```

---

## Deployment Options

### Option 1: Docker

**Dockerfile** (create in project root):
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/NoundryAPIStarter.Api/NoundryAPIStarter.Api.csproj", "src/NoundryAPIStarter.Api/"]
RUN dotnet restore "src/NoundryAPIStarter.Api/NoundryAPIStarter.Api.csproj"
COPY . .
WORKDIR "/src/src/NoundryAPIStarter.Api"
RUN dotnet build "NoundryAPIStarter.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "NoundryAPIStarter.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "NoundryAPIStarter.Api.dll"]
```

**docker-compose.yml**:
```yaml
version: '3.8'

services:
  api:
    build: .
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ASPNETCORE_URLS=http://+:5000
      - DATABASE_CONNECTION_STRING=Host=db;Port=5432;Database=noundryapi;Username=postgres;Password=secret
      - JWT_SECRET=your-production-secret-key-at-least-32-chars
    depends_on:
      - db

  db:
    image: postgres:16
    environment:
      - POSTGRES_DB=noundryapi
      - POSTGRES_USER=postgres
      - POSTGRES_PASSWORD=secret
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  postgres_data:
```

**Deploy:**
```bash
docker-compose up -d
```

### Option 2: Noundry Engine (Recommended)

**Prerequisites:**
1. Update `.env.production` with your production values (see above)
2. Server initialized with `ndng init`
3. Database created with `ndng database`

```bash
# First time setup
ndng init --host your-server.com --key ~/.ssh/id_rsa --email you@email.com
ndng database --type postgres --name noundryapi --user noundryapi_user
ndng add api.yourdomain.com --port 5000 --ssl

# Deploy (reads .env.production automatically)
cd src/NoundryAPIStarter.Api
ndng deploy api.yourdomain.com

# View logs
ndng log api-yourdomain-com
```

**What happens on deploy:**
1. Docker image is built locally
2. `.env.production` is validated (fails if `CHANGE_ME` found)
3. `.env.production` is copied into the container as `.env`
4. Image is transferred to server and started

### Option 3: Azure App Service

1. Create Azure App Service (Linux, .NET 10.0)
2. Configure Application Settings:
   - `DATABASE_CONNECTION_STRING`
   - `JWT_SECRET`
3. Deploy via Azure CLI or GitHub Actions

**Azure CLI:**
```bash
az webapp up --name your-api-name --resource-group your-rg --runtime "DOTNETCORE:10.0"
```

### Option 4: Linux Server (systemd)

1. Copy published files to server:
```bash
scp -r ./publish/* user@server:/var/www/noundryapi/
```

2. Create systemd service (`/etc/systemd/system/noundryapi.service`):
```ini
[Unit]
Description=NoundryAPIStarter
After=network.target

[Service]
WorkingDirectory=/var/www/noundryapi
ExecStart=/usr/bin/dotnet /var/www/noundryapi/NoundryAPIStarter.Api.dll
Restart=always
RestartSec=10
SyslogIdentifier=noundryapi
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5000
Environment=DATABASE_CONNECTION_STRING=Host=localhost;Port=5432;Database=noundryapi;Username=postgres;Password=secret
Environment=JWT_SECRET=your-production-secret

[Install]
WantedBy=multi-user.target
```

3. Enable and start:
```bash
sudo systemctl daemon-reload
sudo systemctl enable noundryapi
sudo systemctl start noundryapi
```

4. Configure nginx reverse proxy:
```nginx
server {
    listen 443 ssl http2;
    server_name api.yourdomain.com;

    ssl_certificate /etc/letsencrypt/live/api.yourdomain.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/api.yourdomain.com/privkey.pem;

    location / {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_cache_bypass $http_upgrade;
    }
}
```

---

## Health Checks

Configure your load balancer or orchestrator with:

| Endpoint | Purpose |
|----------|---------|
| `GET /api/health` | Full health check (includes DB) |
| `GET /api/health/ready` | Readiness probe (K8s) |
| `GET /api/health/live` | Liveness probe (K8s) |

### Kubernetes Probes

```yaml
livenessProbe:
  httpGet:
    path: /api/health/live
    port: 5000
  initialDelaySeconds: 10
  periodSeconds: 30

readinessProbe:
  httpGet:
    path: /api/health/ready
    port: 5000
  initialDelaySeconds: 5
  periodSeconds: 10
```

---

## Database Migrations

Migrations run automatically on startup via Bowtie.

For manual control:
```bash
# Preview migration SQL
nd db migrate --dry-run

# Apply migrations
nd db migrate
```

---

## Logging

Serilog outputs structured logs to console by default.

**Production logging (add to appsettings.Production.json):**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Warning",
      "Override": {
        "Microsoft.AspNetCore": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": {
          "path": "/var/log/noundryapi/log-.txt",
          "rollingInterval": "Day"
        }
      }
    ]
  }
}
```

---

## Security Checklist

- [ ] Use strong `JWT_SECRET` (32+ characters)
- [ ] Use SSL/TLS in production
- [ ] Set `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Configure CORS for your domains only
- [ ] Use secure PostgreSQL password
- [ ] Enable firewall (allow only 443/80)
- [ ] Set up rate limiting appropriate for your load
- [ ] Configure backup for PostgreSQL
- [ ] Monitor health endpoints

---

## Troubleshooting

### Application won't start

1. Check logs: `journalctl -u noundryapi -f`
2. Verify environment variables are set
3. Test database connection string

### Database connection fails

1. Verify PostgreSQL is running
2. Check connection string format
3. Verify database user permissions
4. Check firewall allows port 5432

### JWT authentication fails

1. Verify `JWT_SECRET` matches between deployments
2. Check token hasn't expired
3. Verify token format in Authorization header
