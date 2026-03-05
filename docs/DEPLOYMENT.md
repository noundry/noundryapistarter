# Deployment Guide

---

## Build for Production

```bash
dotnet publish src/NoundryAPIStarter.Api -c Release -o ./publish
```

---

## Environment Variables

| Variable | Description | Required |
|----------|-------------|----------|
| `DATABASE_CONNECTION_STRING` | PostgreSQL connection string | Yes |
| `DATABASE_URL` | Alternative (Railway format) | Alternative |
| `API_KEY` | API key for endpoint authentication | Recommended |
| `ASPNETCORE_ENVIRONMENT` | Set to `Production` | Yes |
| `FORCE_MIGRATIONS` | Force Bowtie migrations (`true`/`false`) | No |
| `Cors__AllowedOrigins__0` | Allowed CORS origin | Recommended |

---

## Deployment Options

### Option 1: Docker (Recommended)

The project includes a multi-stage `Dockerfile`:

```bash
docker build -t noundryapistarter .
docker run -p 8080:8080 \
  -e DATABASE_CONNECTION_STRING="Host=db;Port=5432;Database=noundrystarter;Username=postgres;Password=secret" \
  -e API_KEY="your-api-key" \
  -e ASPNETCORE_ENVIRONMENT=Production \
  noundryapistarter
```

**docker-compose.yml**:
```yaml
version: '3.8'

services:
  api:
    build: .
    ports:
      - "8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - DATABASE_CONNECTION_STRING=Host=db;Port=5432;Database=noundrystarter;Username=postgres;Password=secret
      - API_KEY=your-api-key
    depends_on:
      - db

  db:
    image: postgres:16
    environment:
      - POSTGRES_DB=noundrystarter
      - POSTGRES_USER=postgres
      - POSTGRES_PASSWORD=secret
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  postgres_data:
```

### Option 2: Railway

See [RAILWAY.md](RAILWAY.md) for Railway-specific deployment.

### Option 3: Linux Server (systemd)

1. Publish and copy to server:
```bash
dotnet publish src/NoundryAPIStarter.Api -c Release -o ./publish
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
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5000
Environment=DATABASE_CONNECTION_STRING=Host=localhost;Port=5432;Database=noundrystarter;Username=postgres;Password=secret
Environment=API_KEY=your-api-key

[Install]
WantedBy=multi-user.target
```

3. Enable and start:
```bash
sudo systemctl daemon-reload
sudo systemctl enable noundryapi
sudo systemctl start noundryapi
```

4. Configure nginx reverse proxy with SSL.

---

## Health Checks

| Endpoint | Purpose |
|----------|---------|
| `GET /health` | Application health check |

Configure your load balancer or orchestrator to poll `/health`.

---

## Database Migrations

Bowtie migrations run automatically on startup. Set `FORCE_MIGRATIONS=true` to force migrations in production.

---

## Logging

Serilog outputs structured logs to console. Add file logging for production:

```json
{
  "Serilog": {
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

- [ ] Set a strong `API_KEY`
- [ ] Use SSL/TLS in production
- [ ] Set `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Configure CORS for your domains only
- [ ] Use a secure PostgreSQL password
- [ ] Enable firewall (allow only 443/80)
- [ ] Configure PostgreSQL backups
- [ ] Monitor the `/health` endpoint
