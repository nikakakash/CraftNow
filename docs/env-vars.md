# CraftNow — Environment Variables Reference

Every backend config key in `appsettings.json` maps to an environment variable
using the .NET double-underscore convention: `Section:Key` becomes `Section__Key`.

For **local development**, copy `appsettings.Example.json` to
`appsettings.Development.json` (gitignored) or use `dotnet user-secrets`.
For **production**, set environment variables on your host / Docker / PaaS.

---

## Quick Start (minimum for production)

Generate these before your first deploy:

```bash
# 1. JWT signing key (64 random bytes, base64-encoded)
openssl rand -base64 64

# 2. Admin password (strong, rotate after first login)
openssl rand -base64 24

# 3. PostgreSQL connection string
#    Replace host/port/password with your actual values
echo "Host=db;Port=5432;Database=craftnow;Username=craftnow;Password=YOUR_DB_PASSWORD"
```

Minimal env var set for a working production deploy:

```env
ASPNETCORE_ENVIRONMENT=Production

ConnectionStrings__DefaultConnection=Host=db;Port=5432;Database=craftnow;Username=craftnow;Password=STRONG_DB_PASSWORD
Jwt__Key=YOUR_64_BYTE_BASE64_KEY
Admin__InitialPassword=YOUR_STRONG_ADMIN_PASSWORD

Cors__AllowedOrigins__0=https://craftnow.ge
Cors__AllowedOrigins__1=https://www.craftnow.ge

Email__Provider=Smtp
Email__FromAddress=no-reply@craftnow.ge
Email__FromName=CraftNow
Email__Smtp__Host=smtp-relay.brevo.com
Email__Smtp__Port=587
Email__Smtp__Username=YOUR_BREVO_SMTP_LOGIN
Email__Smtp__Password=YOUR_BREVO_SMTP_KEY
Email__Smtp__UseStartTls=true

NEXT_PUBLIC_API_URL=https://api.craftnow.ge/api/v1
NEXT_PUBLIC_SITE_URL=https://craftnow.ge
```

---

## All Variables

### Database

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `ConnectionStrings__DefaultConnection` | `ConnectionStrings:DefaultConnection` | **Yes** | *(dev: localhost)* | PostgreSQL connection string |

### JWT Authentication

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Jwt__Key` | `Jwt:Key` | **Yes** | *(none)* | Base64-encoded signing key. Must be >= 64 bytes. Startup refuses any key starting with `DEV-` in non-Development environments |
| `Jwt__Issuer` | `Jwt:Issuer` | No | `CraftNow` | Token issuer claim |
| `Jwt__Audience` | `Jwt:Audience` | No | `CraftNow` | Token audience claim |
| `Jwt__AccessTokenMinutes` | `Jwt:AccessTokenMinutes` | No | `15` | Access token lifetime in minutes. Recommended: 15-180 for production |
| `Jwt__RefreshTokenDays` | `Jwt:RefreshTokenDays` | No | `30` | Refresh token lifetime in days |

### Admin Seed Account

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Admin__Email` | `Admin:Email` | No | `admin@craftnow.ge` | Admin login email |
| `Admin__InitialPassword` | `Admin:InitialPassword` | **Yes** (first deploy) | *(none)* | Initial admin password. Startup rejects weak values (`Admin123!`, `changeme`, etc.) in non-Development. Omit to skip admin seeding |
| `Admin__PhoneNumber` | `Admin:PhoneNumber` | No | `+995500000000` | Admin phone number |

### CORS

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Cors__AllowedOrigins__0` | `Cors:AllowedOrigins[0]` | **Yes** | `http://localhost:3000` | First allowed origin. Use `https://craftnow.ge` for production |
| `Cors__AllowedOrigins__1` | `Cors:AllowedOrigins[1]` | No | *(none)* | Additional origin (e.g., `https://www.craftnow.ge`) |

Array syntax: `__0`, `__1`, `__2`, etc. for each origin.

Allowed methods: GET, POST, PATCH, PUT, DELETE, OPTIONS.
Allowed headers: Authorization, Content-Type, Accept, X-Requested-With, X-SignalR-User-Agent.

### Email

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Email__Provider` | `Email:Provider` | No | `Console` | `Console` (logs to stdout) or `Smtp` (sends real email via MailKit) |
| `Email__FromAddress` | `Email:FromAddress` | No | `no-reply@craftnow.ge` | Sender address shown to recipients |
| `Email__FromName` | `Email:FromName` | No | `CraftNow` | Sender display name |
| `Email__Smtp__Host` | `Email:Smtp:Host` | If Smtp | *(none)* | SMTP server hostname (e.g., `smtp-relay.brevo.com`) |
| `Email__Smtp__Port` | `Email:Smtp:Port` | If Smtp | `587` | SMTP port |
| `Email__Smtp__Username` | `Email:Smtp:Username` | If Smtp | *(none)* | SMTP login username |
| `Email__Smtp__Password` | `Email:Smtp:Password` | If Smtp | *(none)* | SMTP password / API key |
| `Email__Smtp__UseStartTls` | `Email:Smtp:UseStartTls` | No | `true` | Use STARTTLS for encryption |

### File Storage

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `FileStorage__Provider` | `FileStorage:Provider` | No | `Local` | `Local` (writes to `wwwroot/uploads/`) or `AzureBlob` |
| `FileStorage__AzureBlob__ConnectionString` | `FileStorage:AzureBlob:ConnectionString` | If AzureBlob | *(none)* | Azure Storage connection string |
| `FileStorage__AzureBlob__ContainerName` | `FileStorage:AzureBlob:ContainerName` | If AzureBlob | `craftnow-uploads` | Blob container name |
| `FileStorage__AzureBlob__PublicBaseUrl` | `FileStorage:AzureBlob:PublicBaseUrl` | If AzureBlob | *(none)* | Public URL prefix for uploaded files |

When using `Local` provider with Docker, mount a volume to persist uploads across
container restarts: `-v /data/craftnow/uploads:/app/wwwroot/uploads`

### Payments

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Payments__Provider` | `Payments:Provider` | No | `NoOp` | `NoOp` (disabled), `BogIPay`, or `TbcPay` |
| `Payments__BogIPay__ClientId` | `Payments:BogIPay:ClientId` | If BogIPay | *(none)* | BOG iPay client ID |
| `Payments__BogIPay__ClientSecret` | `Payments:BogIPay:ClientSecret` | If BogIPay | *(none)* | BOG iPay client secret |
| `Payments__BogIPay__BaseUrl` | `Payments:BogIPay:BaseUrl` | No | `https://ipay.ge/opay/api/v1` | BOG iPay API base URL |
| `Payments__BogIPay__RedirectUrl` | `Payments:BogIPay:RedirectUrl` | If BogIPay | `http://localhost:3000/payments/result` | Post-payment redirect URL |
| `Payments__BogIPay__WebhookSecret` | `Payments:BogIPay:WebhookSecret` | If BogIPay | *(none)* | Webhook signature verification secret |
| `Payments__TbcPay__ApiKey` | `Payments:TbcPay:ApiKey` | If TbcPay | *(none)* | TBC Pay API key |
| `Payments__TbcPay__MerchantId` | `Payments:TbcPay:MerchantId` | If TbcPay | *(none)* | TBC merchant identifier |
| `Payments__TbcPay__BaseUrl` | `Payments:TbcPay:BaseUrl` | No | `https://ipay.tbcbank.ge/v1` | TBC Pay API base URL |
| `Payments__TbcPay__WebhookSecret` | `Payments:TbcPay:WebhookSecret` | If TbcPay | *(none)* | Webhook signature verification secret |

### Frontend (Next.js)

| Env Var | Required | Default | Description |
|---------|----------|---------|-------------|
| `NEXT_PUBLIC_API_URL` | **Yes** | `http://localhost:5000/api/v1` | Backend API URL including `/api/v1` suffix |
| `NEXT_PUBLIC_SITE_URL` | No | `https://craftnow.ge` | Public site URL for SEO metadata, sitemap, and robots.txt |

Set these in `.env.local` (dev) or in your hosting platform's env var UI (Vercel, Railway, etc.).

### Docker / Runtime

| Env Var | Required | Default | Description |
|---------|----------|---------|-------------|
| `ASPNETCORE_ENVIRONMENT` | **Yes** | `Production` | Must be `Production` for prod. `Development` enables Swagger, relaxes JWT/admin guards |
| `ASPNETCORE_URLS` | No | `http://+:8080` | Listen address (set in Dockerfile) |

### PostgreSQL (docker-compose)

| Env Var | Default | Description |
|---------|---------|-------------|
| `POSTGRES_DB` | `craftnow` | Database name |
| `POSTGRES_USER` | `craftnow` | Database user |
| `POSTGRES_PASSWORD` | `craftnow_dev_2024` | **Dev only!** Use a strong password in production |

---

## Startup Guards

The API refuses to start in non-Development environments if:

1. **`Jwt:Key`** is missing or starts with `DEV-`
2. **`Admin:InitialPassword`** is set to a known-weak value (`Admin123!`, `changeme`, `password`, `CHANGE_ME_FIRST_LOGIN`)

Both checks live in `Program.cs` (lines 28-48). If admin seeding should be skipped
entirely, omit `Admin__InitialPassword` — the seeder will log a message and exit cleanly.

---

## Secrets Classification

### Never commit to git

| Variable | Why |
|----------|-----|
| `Jwt__Key` | JWT signing key — leaked key = full auth bypass |
| `Admin__InitialPassword` | Bootstrap admin credentials |
| `ConnectionStrings__DefaultConnection` | Database credentials |
| `Email__Smtp__Password` | SMTP credentials |
| `Payments__BogIPay__ClientSecret` | Payment gateway credentials |
| `Payments__TbcPay__ApiKey` | Payment gateway credentials |
| `FileStorage__AzureBlob__ConnectionString` | Azure Storage credentials |

### Safe to commit (non-secret)

| Variable | Why |
|----------|-----|
| `Jwt__Issuer`, `Jwt__Audience` | Public claim values |
| `Admin__Email`, `Admin__PhoneNumber` | Non-secret identifiers |
| `Cors__AllowedOrigins__*` | Public domain names |
| `Email__FromAddress`, `Email__FromName` | Public sender info |
| `Email__Smtp__Host`, `Email__Smtp__Port` | Public SMTP endpoint info |
| `NEXT_PUBLIC_*` | Embedded in client JS — public by definition |

---

## Rate Limiting Reference

Not configurable via env vars (hardcoded in `AddCraftNowRateLimits.cs`), but
documented here for operational awareness:

| Policy | Limit | Window | Partition | Applied to |
|--------|-------|--------|-----------|-----------|
| *(global)* | 200 req | 1 min | User ID or IP | Every request (except exempt paths) |
| `auth` | 5 req | 1 min | IP | Login, refresh, forgot-password |
| `register` | 3 req | 5 min | IP | Registration |
| `public-read` | 30 req | 1 min | IP | Public GET endpoints |
| `upload` | 20 req | 1 hr | User or IP | File uploads |
| `messaging` | 30 req | 1 min | User or IP | Chat messages, presence heartbeat |

Exempt paths: `/hubs/*`, `/swagger/*`, `/uploads/*`

All rejections return `429` with `Retry-After` header and JSON body:
`{ "error": "Too many requests...", "retryAfter": <seconds> }`

---

## Health Checks

| Endpoint | Type | What it checks |
|----------|------|---------------|
| `GET /healthz` | Liveness | App is running (always 200 if process is up) |
| `GET /readyz` | Readiness | App + database connection (200 only if DB responds) |

Use `/healthz` for container restart decisions, `/readyz` for load balancer routing.
