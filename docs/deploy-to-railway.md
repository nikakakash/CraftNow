# CraftNow — Deploy to Railway

Railway hosts the whole stack on one platform: **API**, **web** (Next.js), and
**managed Postgres** (with backups). File storage stays on **Cloudflare R2**
(see `docs/env-vars.md`). Redis is added later, only when scaling the API to 2+
replicas.

> **Railway does not use `docker-compose`.** Each app is its own Railway service,
> built from its own Dockerfile. The compose files are for the self-host path only.

Estimated cost on the **Hobby** plan: ~$10–20/mo usage-based (API + web + Postgres).
Set a usage/spend alert.

---

## One-time repo setup (already done)

These files are committed so Railway builds correctly without manual UI fiddling:

- `railway.json` (repo root) — tells the **API** service to build from
  `src/CraftNow.API/Dockerfile` (repo-root context) with a `/healthz` healthcheck.
- `src/web/railway.json` — tells the **web** service to build from its Dockerfile.
- `.dockerignore` — slims the API image (excludes `src/web`, `tests`, docs, etc.).

---

## Service 1 — API

1. **New Project → Deploy from GitHub repo** → select the CraftNow repo.
2. **Settings → Source → Root Directory:** `/` (repo root). This is what makes the
   root `railway.json` apply, so the build uses the API Dockerfile (not Railpack).
3. **Settings → Networking:** Generate Domain (or attach `api.craftnow.ge`).
4. **Variables** (see full list below). The DB connection references the Postgres
   service created in Service 3.
5. Keep **Replicas = 1** (SignalR is in-memory; multi-replica needs Redis first).

## Service 2 — Web (Next.js)

1. In the same project: **New → GitHub Repo → same CraftNow repo**.
2. **Settings → Source → Root Directory:** `src/web` (this is essential — it makes
   `src/web/railway.json` apply and uses the web Dockerfile).
3. **Variables / Build args:**
   - `NEXT_PUBLIC_API_URL = https://<api-domain>/api/v1`
   - `NEXT_PUBLIC_SITE_URL = https://craftnow.ge`
4. **Networking:** attach `craftnow.ge` (and `www.craftnow.ge`).

## Service 3 — Postgres

1. **New → Database → PostgreSQL** (managed; enable backups).
2. **Settings → Networking: leave Public Networking OFF.** The API reaches the database
   over Railway's private network. Enabling the TCP proxy puts Postgres on the open
   internet with only its password in front of it. Verify `${{Postgres.PGHOST}}` below
   resolves to `*.railway.internal` and not `*.proxy.rlwy.net`.
3. No further config — the API references its variables (below).

## Service 4 — Redis (later, only when scaling)

Add **New → Database → Redis** only when you run 2+ API replicas, then set
`Redis__ConnectionString` on the API and wire the SignalR backplane in code.
Not needed at launch.

---

## API environment variables

Wire Postgres by referencing the Postgres service's variables:

```
ConnectionStrings__DefaultConnection=Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}};Ssl Mode=Require
```

Core:
```
ASPNETCORE_ENVIRONMENT=Production
Jwt__Key=<64-byte base64 — openssl rand -base64 64>
Jwt__Issuer=CraftNow
Jwt__Audience=CraftNow
Jwt__AccessTokenMinutes=15
Jwt__RefreshTokenDays=30
Jwt__RefreshTokenAbsoluteDays=90
Jwt__RefreshTokenGraceSeconds=60
Admin__Email=craftnowteam@gmail.com
Admin__InitialPassword=<strong password>
Admin__PhoneNumber=+995591708749
Cors__AllowedOrigins__0=https://craftnow.ge
Cors__AllowedOrigins__1=https://www.craftnow.ge
```

File storage (Cloudflare R2):
```
FileStorage__Provider=R2
FileStorage__R2__AccessKeyId=<r2 access key id>
FileStorage__R2__SecretAccessKey=<r2 secret access key>
AWS_REQUEST_CHECKSUM_CALCULATION=when_required
AWS_RESPONSE_CHECKSUM_VALIDATION=when_required
```
(AccountId, Bucket, PublicBaseUrl=`https://cdn.craftnow.ge` ship in appsettings.json.)

Email (Brevo SMTP):
```
Email__Provider=Smtp
Email__FromAddress=craftnowteam@gmail.com
Email__FromName=CraftNow
Email__Smtp__Host=smtp-relay.brevo.com
Email__Smtp__Port=587
Email__Smtp__Username=<brevo login>
Email__Smtp__Password=<brevo smtp key>
Email__Smtp__UseStartTls=true
```

Payments (Flitt — coin purchases). Leave `Payments__Provider=NoOp` to keep payments
off. To turn them on, add the block below and restart the API service. Start with your
**sandbox** credentials to test on prod; swap in the **live** `MerchantId` + `PaymentKey`
(from the Flitt merchant portal) when you're ready for real money — no code change.
```
Payments__Provider=Flitt
Payments__Flitt__MerchantId=<merchant id>
Payments__Flitt__PaymentKey=<payment key — secret>
Payments__Flitt__ResponseUrl=https://craftnow.ge/payments/result
Payments__Flitt__CallbackUrl=https://craftnow-production.up.railway.app/api/v1/payments/webhook
```
`CallbackUrl` must be the **public API** host (Flitt calls it server-to-server).
`ResponseUrl` is the **frontend** page the payer returns to. Update both to your live
custom domains if/when you attach `api.craftnow.ge`.

Full reference: `docs/env-vars.md`.

---

## Cloudflare DNS

| Type  | Name  | Content | Proxy |
|-------|-------|---------|-------|
| CNAME | `@` / `www` | web service's Railway domain | Proxied (orange) |
| CNAME | `api` | API service's Railway domain | Proxied (orange) |
| CNAME | `cdn` | (already set) → R2 bucket | Proxied |

SSL/TLS mode: Full (strict).

---

## Verify after deploy

```bash
curl https://api.craftnow.ge/healthz     # API liveness
curl https://api.craftnow.ge/readyz      # API + DB readiness
curl -I https://craftnow.ge              # frontend
```

The API runs EF migrations automatically on startup, so the database schema is
created on first boot (watch the deploy logs for the migration output).

---

## Notes & gotchas

- **The original failure** was Railway's Railpack auto-detecting the monorepo root
  and not finding a single buildable app. The committed `railway.json` files fix
  this by pinning each service to its Dockerfile.
- **Keep API replicas = 1** until a Redis backplane is added — SignalR chat/presence
  is per-instance in memory.
- **Web root directory must be `src/web`** — if left at repo root it would wrongly
  pick up the API's `railway.json`.
- Railway Postgres exposes `PG*` and `DATABASE_URL`; the API needs the Npgsql
  `ConnectionStrings__DefaultConnection` format shown above, not `DATABASE_URL`.
