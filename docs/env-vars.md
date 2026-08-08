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
Email__FromAddress=craftnowteam@gmail.com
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
| `Jwt__AccessTokenMinutes` | `Jwt:AccessTokenMinutes` | No | `15` | Access token lifetime in minutes. Keep short — the SecurityStamp check that kills banned / password-changed sessions is cached 30s, so a long access token is the one credential that outlives a revocation |
| `Jwt__RefreshTokenDays` | `Jwt:RefreshTokenDays` | No | `30` | **Idle** timeout. Sliding — every rotation pushes it forward, so an active user never trips it. Matches Auth0's default idle lifetime |
| `Jwt__RefreshTokenAbsoluteDays` | `Jwt:RefreshTokenAbsoluteDays` | No | `90` | **Hard ceiling** on total session age, set at login and never extended by rotation. After this the user must log in again regardless of activity |
| `Jwt__RefreshTokenGraceSeconds` | `Jwt:RefreshTokenGraceSeconds` | No | `60` | Rotation overlap window. A client that lost its response can retry with the old token inside this window and gets a fresh one; past it, the replay is treated as theft and every session for that user is revoked |

#### On the two refresh clocks

NIST SP 800-63B: *"A definite reauthentication overall timeout SHALL be established, which
SHOULD be no more than 30 days at AAL1."* The OWASP Session Management Cheat Sheet requires
an absolute timeout on all sessions. CraftNow is AAL1 (password only, no MFA), and credits
are bought with real GEL, so a hijacked session has spendable value.

We run **90 days rather than NIST's 30** — a deliberate, documented deviation (ASVS permits
these when justified). CraftNow users book a craftsman a couple of times a year; a monthly
forced re-login would be pure friction with little real gain. Lower it by setting this env
var if that trade-off ever changes; no code change is needed.

The grace window exists because a client on a flaky mobile connection can send a refresh,
never receive the response, and retry with the token it still holds. That is not an attack.
Auth0 ships the same mechanism as "Rotation Overlap Period" for exactly this reason. Setting
it to `0` makes reuse detection maximally strict and will occasionally log out honest users.

### Admin Seed Account

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Admin__Email` | `Admin:Email` | No | `craftnowteam@gmail.com` | Admin login email |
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
| `Email__FromAddress` | `Email:FromAddress` | No | `craftnowteam@gmail.com` | Sender address shown to recipients |
| `Email__FromName` | `Email:FromName` | No | `CraftNow` | Sender display name |
| `Email__Smtp__Host` | `Email:Smtp:Host` | If Smtp | *(none)* | SMTP server hostname (e.g., `smtp-relay.brevo.com`) |
| `Email__Smtp__Port` | `Email:Smtp:Port` | If Smtp | `587` | SMTP port |
| `Email__Smtp__Username` | `Email:Smtp:Username` | If Smtp | *(none)* | SMTP login username |
| `Email__Smtp__Password` | `Email:Smtp:Password` | If Smtp | *(none)* | SMTP password / API key |
| `Email__Smtp__UseStartTls` | `Email:Smtp:UseStartTls` | No | `true` | Use STARTTLS for encryption |

### File Storage

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `FileStorage__Provider` | `FileStorage:Provider` | No | `Local` | `Local` (writes to `wwwroot/uploads/`) or `R2` (Cloudflare R2, S3-compatible). Use `R2` in production |
| `FileStorage__R2__AccountId` | `FileStorage:R2:AccountId` | If R2 | *(in appsettings.json)* | Cloudflare account id (hex string from the dashboard URL) |
| `FileStorage__R2__Bucket` | `FileStorage:R2:Bucket` | If R2 | `craftnow-uploads` | R2 bucket name |
| `FileStorage__R2__PublicBaseUrl` | `FileStorage:R2:PublicBaseUrl` | If R2 | *(in appsettings.json)* | Public URL prefix files are served from — the R2 custom domain (`https://cdn.craftnow.ge`) or the bucket's r2.dev URL |
| `FileStorage__R2__AccessKeyId` | `FileStorage:R2:AccessKeyId` | If R2 | *(none)* | **Secret.** R2 API token Access Key ID |
| `FileStorage__R2__SecretAccessKey` | `FileStorage:R2:SecretAccessKey` | If R2 | *(none)* | **Secret.** R2 API token Secret Access Key |

The non-secret R2 values (AccountId, Bucket, PublicBaseUrl) ship in `appsettings.json`,
so for production you typically only need `FileStorage__Provider=R2` plus the two secret keys.

**R2 checksum compatibility:** recent AWS SDK versions attach CRC checksums that R2
rejects with a 400. Set these two env vars in production to keep uploads working:

```env
AWS_REQUEST_CHECKSUM_CALCULATION=when_required
AWS_RESPONSE_CHECKSUM_VALIDATION=when_required
```

When using `Local` provider with Docker, mount a volume to persist uploads across
container restarts: `-v /data/craftnow/uploads:/app/wwwroot/uploads`

### Payments

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Payments__Provider` | `Payments:Provider` | No | `NoOp` | `NoOp` (disabled), `Flitt`, `BogIPay`, or `TbcPay` |
| `Payments__Flitt__MerchantId` | `Payments:Flitt:MerchantId` | If Flitt | *(none)* | Flitt merchant id (sandbox **or** live — this is what switches test vs. production) |
| `Payments__Flitt__PaymentKey` | `Payments:Flitt:PaymentKey` | If Flitt | *(none)* | **Secret.** Flitt payment key — signs requests, verifies callbacks |
| `Payments__Flitt__BaseUrl` | `Payments:Flitt:BaseUrl` | No | `https://pay.flitt.com` | Flitt API base (same host for sandbox and live) |
| `Payments__Flitt__ResponseUrl` | `Payments:Flitt:ResponseUrl` | If Flitt | `http://localhost:3000/payments/result` | **Frontend** page the payer returns to. Prod: `https://craftnow.ge/payments/result` |
| `Payments__Flitt__CallbackUrl` | `Payments:Flitt:CallbackUrl` | If Flitt | *(empty)* | Public **API** webhook. Prod: `https://craftnow-production.up.railway.app/api/v1/payments/webhook`. Leave empty in dev (localhost is unreachable — the result page reconciles instead) |
| `Payments__BogIPay__ClientId` | `Payments:BogIPay:ClientId` | If BogIPay | *(none)* | BOG iPay client ID |
| `Payments__BogIPay__ClientSecret` | `Payments:BogIPay:ClientSecret` | If BogIPay | *(none)* | BOG iPay client secret |
| `Payments__BogIPay__BaseUrl` | `Payments:BogIPay:BaseUrl` | No | `https://ipay.ge/opay/api/v1` | BOG iPay API base URL |
| `Payments__BogIPay__RedirectUrl` | `Payments:BogIPay:RedirectUrl` | If BogIPay | `http://localhost:3000/payments/result` | Post-payment redirect URL |
| `Payments__BogIPay__WebhookSecret` | `Payments:BogIPay:WebhookSecret` | If BogIPay | *(none)* | Webhook signature verification secret |
| `Payments__TbcPay__ApiKey` | `Payments:TbcPay:ApiKey` | If TbcPay | *(none)* | TBC Pay API key |
| `Payments__TbcPay__MerchantId` | `Payments:TbcPay:MerchantId` | If TbcPay | *(none)* | TBC merchant identifier |
| `Payments__TbcPay__BaseUrl` | `Payments:TbcPay:BaseUrl` | No | `https://ipay.tbcbank.ge/v1` | TBC Pay API base URL |
| `Payments__TbcPay__WebhookSecret` | `Payments:TbcPay:WebhookSecret` | If TbcPay | *(none)* | Webhook signature verification secret |

**Flitt (active provider — coin purchases):** the code and API host are identical for
test and production; **the credentials decide which mode you're in.** Use your sandbox
`MerchantId` + `PaymentKey` to test, then swap in the live pair (activated in the Flitt
merchant portal) to take real money — no code change, just restart. To enable:
`Payments__Provider=Flitt` plus the four `Payments__Flitt__*` vars above. To disable, set
`Payments__Provider=NoOp`. The Flitt *Credit private key* (payouts) is **not** used yet.

### Coins (Credits)

Craftsmen are charged coins when they **accept** a client's offer or direct booking —
never for browsing or applying. See `docs/monetization-roadmap.md` for the full model.

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `Credits__FreeStage` | `Credits:FreeStage` | No | `false` | `true` makes the whole coin system dormant — every accept costs 0, every job reads as unlocked, and the frontend hides balance/purchase UI. One-variable rollback if coin cost is strangling supply |
| `Credits__InitialGrant` | `Credits:InitialGrant` | No | `7` | One-time signup bonus, granted when an admin **approves the craftsman's verification** (not at registration). Idempotent |
| `Credits__Packs__{n}__Type` | `Credits:Packs[n]:Type` | No | `Starter` / `Standard` / `Pro` | Coin pack name |
| `Credits__Packs__{n}__PriceGel` | `Credits:Packs[n]:PriceGel` | No | `20` / `55` / `110` | Pack price in GEL |
| `Credits__Packs__{n}__Credits` | `Credits:Packs[n]:Credits` | No | `15` / `45` / `100` | Coins in the pack |

**Accept cost is not configurable.** It is derived from the job's budget by
`CreditService.CalculateUnlockCost` (2 / 3 / 4 / 6 coins) and served per job on
`JobRequestDto.AcceptCost`; `CreditBalanceDto` also publishes `BaseAcceptCost` and
`MaxAcceptCost` for the base-tier price and the displayed range. A `Credits:OfferAcceptCost`
setting used to exist and silently disagreed with what was charged — it is gone; setting
it now does nothing.

Packs ship in `appsettings.json`; override the whole array via env vars only if you
need different pricing per environment. Coins cannot be **bought** at all until
`Payments__Provider` is set to a real gateway — until then they arrive only via the
signup grant, referral rewards (10 coins, hardcoded in `ReferralService`), and admin grants.

### Job Requests

| Env Var | Config Key | Required | Default | Description |
|---------|-----------|----------|---------|-------------|
| `JobRequests__MaxApplicants` | `JobRequests:MaxApplicants` | No | `5` | Maximum craftsmen who may apply to a single job. Keeps leads competitive and stops clients being flooded. Applicant #6 gets a 400 |

### Frontend (Next.js)

| Env Var | Required | Default | Description |
|---------|----------|---------|-------------|
| `NEXT_PUBLIC_API_URL` | **Yes** | `http://localhost:5000/api/v1` | Backend API URL including `/api/v1` suffix |
| `NEXT_PUBLIC_SITE_URL` | No | `https://craftnow.ge` | Public site URL for SEO metadata, sitemap, and robots.txt |

Set these in `.env.local` (dev) or in the Railway service's **Variables** tab (prod).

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
| `FileStorage__R2__AccessKeyId` | R2 API token — write access to your bucket |
| `FileStorage__R2__SecretAccessKey` | R2 API token secret |

### Safe to commit (non-secret)

| Variable | Why |
|----------|-----|
| `Jwt__Issuer`, `Jwt__Audience` | Public claim values |
| `Admin__Email`, `Admin__PhoneNumber` | Non-secret identifiers |
| `Cors__AllowedOrigins__*` | Public domain names |
| `Email__FromAddress`, `Email__FromName` | Public sender info |
| `Email__Smtp__Host`, `Email__Smtp__Port` | Public SMTP endpoint info |
| `FileStorage__R2__AccountId`, `FileStorage__R2__Bucket`, `FileStorage__R2__PublicBaseUrl` | Non-secret bucket coordinates / public URL |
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
