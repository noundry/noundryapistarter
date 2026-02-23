# Deploy to Railway

This guide covers deploying NoundryAPIStarter to [Railway](https://railway.com) for production hosting.

> NoundryAPIStarter supports both **Noundry Engine** (dev/preview) and **Railway** (production cloud) deployments. See `DEPLOYMENT.md` for all deployment options.

---

## One-Click Deploy

<!-- Replace YOUR_TEMPLATE_CODE with your actual Railway template code after creating the template -->

[![Deploy on Railway](https://railway.com/button.svg)](https://railway.com/new/template/YOUR_TEMPLATE_CODE)

This deploys a complete stack:
- **NoundryAPIStarter** API service
- **PostgreSQL** database with persistent volume
- Automatic SSL certificate and public domain
- Auto-generated JWT secret
- Pre-configured health checks and restart policy

---

## CLI Deployment

### Prerequisites

- [Railway CLI](https://docs.railway.com/guides/cli) installed
- Railway account (Hobby plan or higher)

```bash
# Install Railway CLI
npm install -g @railway/cli

# Login
railway login
```

### Step 1: Create Project

```bash
cd src/NoundryAPIStarter.Api

# Create a new Railway project
railway init -n "noundry-api"
```

### Step 2: Add PostgreSQL

```bash
railway add -d postgres
```

### Step 3: Link Your App Service

```bash
railway service
# Select your API service (not the Postgres service)
```

### Step 4: Configure Variables

```bash
# Wire the database connection (uses Railway private networking)
railway variables --set "DATABASE_CONNECTION_STRING=\${{Postgres.DATABASE_URL}}"

# Required
railway variables --set "ASPNETCORE_ENVIRONMENT=Production"

# Generate a JWT secret (run locally, paste the output)
# PowerShell: [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
# Linux/Mac: openssl rand -base64 32
railway variables --set "JWT_SECRET=YOUR_GENERATED_SECRET"

# OAuth providers (optional)
railway variables --set "GOOGLE_CLIENT_ID="
railway variables --set "GOOGLE_CLIENT_SECRET="
railway variables --set "GITHUB_CLIENT_ID="
railway variables --set "GITHUB_CLIENT_SECRET="

# SMTP for email (optional)
railway variables --set "SMTP_HOST="
railway variables --set "SMTP_PORT=587"
railway variables --set "SMTP_USERNAME="
railway variables --set "SMTP_PASSWORD="
railway variables --set "SMTP_FROM_EMAIL="
```

**Note:** `${{Postgres.DATABASE_URL}}` is Railway's reference variable syntax. The `DatabaseUrlParser` in Program.cs converts the `postgresql://` URL format into Npgsql's `Host=...;Port=...` format automatically.

### Step 5: Deploy

```bash
railway up
```

### Step 6: Generate Public Domain

```bash
railway domain
```

### Step 7: Update CORS

```bash
# Add your Railway domain to allowed origins
railway variables --set "Cors__AllowedOrigins__0=https://your-app.up.railway.app"
```

### Step 8: Verify

```bash
# Follow logs
railway logs -f

# Check health
curl https://your-app.up.railway.app/api/health

# Open API docs
# https://your-app.up.railway.app/scalar/v1
```

---

## GitHub Integration

For automatic deployments on push:

1. Push your code to GitHub
2. In Railway dashboard, connect your service to the GitHub repo
3. Set **Root Directory** to `src/NoundryAPIStarter.Api`
4. Set **Config File Path** to `src/NoundryAPIStarter.Api/railway.json`
5. Enable **Wait for CI** if you have GitHub Actions running tests

Every push to your main branch triggers a new deployment with zero-downtime health check transitions.

### PR Preview Environments

Railway can create ephemeral environments for pull requests:

1. In Railway dashboard, go to **Project Settings > Environments**
2. Enable **PR Environments**
3. Each PR gets its own database, domain, and services

The `railway.json` configures PR environments to sleep when idle to reduce cost.

---

## Template Setup (For Template Creators)

To create the Railway template for NoundryAPIStarter:

1. Deploy the project to Railway using the CLI steps above
2. Go to **Project Settings > Generate Template**
3. In the Template Composer, configure variables:

| Service | Variable | Default | Optional |
|---------|----------|---------|----------|
| api | `ASPNETCORE_ENVIRONMENT` | `Production` | No |
| api | `DATABASE_CONNECTION_STRING` | `${{Postgres.DATABASE_URL}}` | No |
| api | `JWT_SECRET` | `${{secret(32)}}` | No |
| api | `GOOGLE_CLIENT_ID` | | Yes |
| api | `GOOGLE_CLIENT_SECRET` | | Yes |
| api | `GITHUB_CLIENT_ID` | | Yes |
| api | `GITHUB_CLIENT_SECRET` | | Yes |
| api | `SMTP_HOST` | | Yes |
| api | `SMTP_PORT` | `587` | Yes |
| api | `SMTP_USERNAME` | | Yes |
| api | `SMTP_PASSWORD` | | Yes |
| api | `SMTP_FROM_EMAIL` | | Yes |
| Postgres | `POSTGRES_USER` | `railway` | No |
| Postgres | `POSTGRES_PASSWORD` | `${{secret(32)}}` | No |
| Postgres | `POSTGRES_DB` | `noundryapistarter` | No |

4. Ensure the Postgres service has a volume mounted at `/var/lib/postgresql/data`
5. Set the API service **Root Directory** to `src/NoundryAPIStarter.Api`
6. Publish the template and update the deploy button URL in this file

---

## Variable Reference

### Required Variables

| Variable | Description | Example |
|----------|-------------|---------|
| `DATABASE_CONNECTION_STRING` | PostgreSQL connection string (or use `DATABASE_URL`) | `${{Postgres.DATABASE_URL}}` |
| `JWT_SECRET` | Token signing key (min 32 chars, base64) | `openssl rand -base64 32` |
| `ASPNETCORE_ENVIRONMENT` | Runtime environment | `Production` |

### Automatically Provided by Railway

| Variable | Description |
|----------|-------------|
| `PORT` | Port the app must listen on (handled in Program.cs) |
| `RAILWAY_PUBLIC_DOMAIN` | Public domain assigned to the service |
| `RAILWAY_PRIVATE_DOMAIN` | Internal `*.railway.internal` hostname |

### Connection String Resolution

The application resolves the database connection in this order:

1. `DATABASE_CONNECTION_STRING` env var (Noundry Engine format: `Host=...;Port=...`)
2. `DATABASE_URL` env var (Railway format: `postgresql://user:pass@host:port/db` -- auto-parsed)
3. `DATABASE_PRIVATE_URL` env var (Railway internal networking)
4. `ConnectionStrings:DefaultConnection` from appsettings
5. Development fallback (localhost)

---

## Architecture on Railway

```
Internet
    |
    v
[Railway Edge / TLS Termination]
    |
    v
[NoundryAPIStarter]  --private-->  [PostgreSQL]
    port: $PORT                     port: 5432
    /api/health                     volume: /var/lib/postgresql/data
    /scalar/v1 (docs)
```

- Railway terminates TLS and forwards HTTP to the app
- `UseForwardedHeaders()` ensures correct HTTPS scheme detection
- PostgreSQL is accessible only via Railway's private network (`*.railway.internal`)
- Health checks at `/api/health` ensure zero-downtime deployments
- Scalar API docs available at `/scalar/v1`

---

## Multi-Service Architecture

When pairing NoundryAPIStarter with a frontend (e.g., NounJS), use Railway's private networking:

```bash
# In the frontend service, reference the API's internal domain
railway variables --set "API_URL=http://\${{api.RAILWAY_PRIVATE_DOMAIN}}:\${{api.PORT}}" --service frontend
```

All inter-service traffic over the private network has zero egress cost and lower latency.

---

## Health Endpoints

| Endpoint | Purpose | Auth |
|----------|---------|------|
| `GET /api/health` | Full health check (includes DB) | None |
| `GET /api/health/ready` | Readiness probe | None |
| `GET /api/health/live` | Liveness probe | None |

Railway uses `/api/health` (configured in `railway.json`) to verify deployments before routing traffic.

---

## Troubleshooting

### App returns 502 / health check fails

- Verify `PORT` binding: the app reads `PORT` env var automatically
- Check build logs: `railway logs -b`
- Check deploy logs: `railway logs -d`

### Database connection fails

- Verify `DATABASE_CONNECTION_STRING` or `DATABASE_URL` is set
- For private networking, use `DATABASE_PRIVATE_URL` for lower latency
- Check the PostgreSQL service is running in the Railway dashboard

### HTTPS redirect loop

- `UseForwardedHeaders()` must run before `UseHttpsRedirection()` (already configured)
- Railway terminates TLS at the edge; the app runs HTTP internally

### JWT authentication fails

- Verify `JWT_SECRET` is set and at least 32 characters
- Ensure the same secret is used across all replicas (Railway handles this)
- Check token expiration (15 min for access, 7 days for refresh)

### Build fails (NuGet restore)

- `nuget.config` with Noundry package source credentials must be in the build context
- Verify `nuget.config` exists in `src/NoundryAPIStarter.Api/`

### CORS errors

- Add your Railway domain to `Cors:AllowedOrigins` via env var or appsettings
- Use `Cors__AllowedOrigins__0=https://your-domain.up.railway.app` syntax for array values
