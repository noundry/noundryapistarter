# Deploy to Railway

Deploy NoundryAPIStarter to [Railway](https://railway.com).

---

## CLI Deployment

### Prerequisites

- [Railway CLI](https://docs.railway.com/guides/cli) installed
- Railway account (Hobby plan or higher)

```bash
npm install -g @railway/cli
railway login
```

### Step 1: Create Project

```bash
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
# Database connection (uses Railway private networking)
railway variables --set "DATABASE_CONNECTION_STRING=\${{Postgres.DATABASE_URL}}"

# Required
railway variables --set "ASPNETCORE_ENVIRONMENT=Production"

# API key for endpoint authentication
railway variables --set "API_KEY=your-secure-api-key"

# CORS (after generating a domain)
railway variables --set "Cors__AllowedOrigins__0=https://your-app.up.railway.app"
```

### Step 5: Deploy

```bash
railway up
```

### Step 6: Generate Public Domain

```bash
railway domain
```

### Step 7: Verify

```bash
railway logs -f
curl https://your-app.up.railway.app/health
```

---

## GitHub Integration

For automatic deployments on push:

1. Push your code to GitHub
2. In Railway dashboard, connect your service to the GitHub repo
3. Every push to main triggers a new deployment

---

## Variable Reference

### Required Variables

| Variable | Description | Example |
|----------|-------------|---------|
| `DATABASE_CONNECTION_STRING` | PostgreSQL connection | `${{Postgres.DATABASE_URL}}` |
| `ASPNETCORE_ENVIRONMENT` | Runtime environment | `Production` |

### Recommended Variables

| Variable | Description |
|----------|-------------|
| `API_KEY` | API key for authentication |
| `FORCE_MIGRATIONS` | Force Bowtie migrations (`true`) |
| `Cors__AllowedOrigins__0` | Allowed CORS origin |

### Connection String Resolution

The application resolves the database connection in this order:

1. `ConnectionStrings:DefaultConnection` from appsettings
2. `DATABASE_URL` env var
3. `DATABASE_CONNECTION_STRING` env var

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
    /health                         volume: /var/lib/postgresql/data
    /scalar/v1 (docs)
```

- Railway terminates TLS and forwards HTTP to the app
- PostgreSQL is accessible only via Railway's private network
- Health checks at `/health` ensure zero-downtime deployments

---

## Troubleshooting

### App returns 502 / health check fails

- Check build logs: `railway logs -b`
- Check deploy logs: `railway logs -d`
- Verify the app binds to `$PORT`

### Database connection fails

- Verify `DATABASE_CONNECTION_STRING` is set
- Check the PostgreSQL service is running in the dashboard

### Build fails (NuGet restore)

- All Noundry packages are on nuget.org — no custom NuGet source needed
- Ensure `nuget.config` is in the build context (the Dockerfile copies it)

### CORS errors

- Add your Railway domain to `Cors:AllowedOrigins`
- Use `Cors__AllowedOrigins__0=https://your-domain.up.railway.app` syntax
