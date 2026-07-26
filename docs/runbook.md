# CraftNow — Operations Runbook

Every emergency / operational procedure for CraftNow. Lives with the code so
it stays in sync.

**Stack:** API + Next.js on **Railway**, **Railway managed Postgres**, file
storage on **Cloudflare R2**, email via **Brevo** (SMTP), payments via **Flitt**.

Severity levels used below:

- **Sev 1** — Site down / auth broken / data loss risk. Page immediately.
- **Sev 2** — Degraded (slow, partial outage, one feature broken).
- **Sev 3** — Cosmetic / low-impact.

---

## 1. Quick diagnostics

Before touching anything:

| Signal | Where | What good looks like |
|--------|-------|----------------------|
| API liveness | `GET /healthz` | `200 Healthy` |
| API readiness | `GET /readyz` | `200 Healthy` (DB reachable) |
| Swagger | `GET /swagger` (dev only) | Page renders |
| Logs | Railway → service → **Deploy logs / Observability**, or `logs/craftnow-*.log` locally | One JSON line per request, no repeating `Fatal` |
| Frontend | `GET /` | SSR renders, no 5xx |

If `/readyz` fails but `/healthz` succeeds → database problem, jump to §5.

---

## 2. Rotate the JWT signing key

Never reuse a leaked key. Rotating invalidates every existing access token
(users need a token refresh) but **not** refresh tokens — those are random,
cryptographically independent strings.

1. Generate a new 64-byte key:

   ```bash
   openssl rand -base64 64
   ```

2. Update `Jwt__Key` in the Railway **api** service → **Variables**, then
   redeploy/restart the service.

3. Clients holding old access tokens get 401 on the next request and silently
   refresh via `/auth/refresh` (access token lifetime is 15 min).

4. **If the key was leaked**, also force every user to re-login:

   ```sql
   UPDATE "RefreshTokens" SET "RevokedAt" = now() WHERE "RevokedAt" IS NULL;
   ```

---

## 3. Promote a user to admin

Admins can promote via the admin panel. To promote the very first user, or
when the admin panel itself is broken:

```sql
-- Find the user id
SELECT "Id", "Email", "Role" FROM "AspNetUsers" WHERE "Email" = 'nika@example.com';

-- Set role and attach Identity role
UPDATE "AspNetUsers" SET "Role" = 3 WHERE "Email" = 'nika@example.com';

INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id"
FROM "AspNetUsers" u, "AspNetRoles" r
WHERE u."Email" = 'nika@example.com' AND r."Name" = 'Admin'
ON CONFLICT DO NOTHING;
```

Also force a password change on next login:

```sql
UPDATE "AspNetUsers" SET "MustChangePassword" = true WHERE "Email" = 'nika@example.com';
```

---

## 4. Ban / un-ban a user

Admin panel path: `/admin/users/{id}` → toggle ban.

SQL fallback:

```sql
UPDATE "AspNetUsers" SET "IsBanned" = true WHERE "Email" = 'badactor@example.com';

-- Kill all their active refresh tokens so the JWT becomes useless within 15min
UPDATE "RefreshTokens" r
SET "RevokedAt" = now()
WHERE r."UserId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'badactor@example.com')
  AND r."RevokedAt" IS NULL;
```

Ban status (and the `ssv` SecurityStamp check) is cached for 30 seconds — expect
up to a 30s grace period before API calls start returning 401. To make it
immediate, restart the API.

---

## 5. Database outage / migration rollback

### Detecting

- `/readyz` returns `503`.
- Logs full of `Npgsql.PostgresException` or connection-refused errors.

### Postgres down

```bash
# Local / Docker
docker compose ps
docker compose up -d db          # restart DB only
docker compose logs -f db        # tail
```

For **Railway Postgres**: check the plugin's status in the Railway dashboard,
its metrics, and recent deploy events. Railway restarts the managed instance;
there is no `az`/CLI server to bounce yourself.

### Applying migrations safely in prod

```bash
# From a workstation with network access to prod DB
cd src/CraftNow.API

# Inspect what's pending
dotnet ef migrations list --connection "$PROD_CONN"

# Apply
dotnet ef database update --connection "$PROD_CONN"
```

Never run `Database.EnsureCreated()` against a migrated DB. Never
`docker compose down -v` against a prod volume.

### Rolling back a bad migration

1. Identify the last good migration:

   ```bash
   dotnet ef migrations list --connection "$PROD_CONN"
   ```

2. Roll the DB back:

   ```bash
   dotnet ef database update <LastGoodMigration> --connection "$PROD_CONN"
   ```

3. Deploy an API build that matches that schema.
4. Remove the bad migration from source, generate a corrected one.

If a migration already dropped data that matters, restore from the most
recent backup — there is no magic way back.

---

## 6. Storage (Cloudflare R2)

Production file storage is **Cloudflare R2** (`R2FileStorage`), served from the
`cdn.craftnow.ge` custom domain. `FileStorage__Provider = R2` in prod; `Local`
(which writes to the container's ephemeral disk) is dev-only.

If uploads start failing:

- [ ] Check `FileStorage__R2__AccessKeyId` / `SecretAccessKey` are set and the
      token still has read/write on the `craftnow-uploads` bucket.
- [ ] Confirm the bucket and the `cdn.craftnow.ge` binding still exist in the
      Cloudflare R2 dashboard.
- [ ] Verify `FileStorage__R2__PublicBaseUrl` matches the public URL that image
      links are generated against.

To rotate the R2 credentials: create a new R2 API token, update the two Railway
variables, redeploy. Old objects keep their URLs (the bucket is unchanged).

---

## 7. Email (Brevo SMTP)

Transactional email goes through **Brevo** via `SmtpEmailSender`. Config:

```
Email__Provider        = Smtp
Email__Smtp__Host      = smtp-relay.brevo.com
Email__Smtp__Port      = 587
Email__Smtp__Username  = ...
Email__Smtp__Password  = ...
Email__Smtp__UseStartTls = true
Email__FromAddress     = craftnowteam@gmail.com
Email__FromName        = CraftNow
```

If mail stops arriving:

- [ ] Check the Brevo dashboard for send failures / suspended account.
- [ ] Confirm SPF / DKIM DNS records for the sending domain are still valid.
- [ ] Send a test via the "forgot password" flow to a real inbox.
- [ ] In dev, `Email__Provider = Console` prints the message to the log instead.

---

## 8. Payments (Flitt)

The live gateway is selected via `Payments:Provider`; default is `NoOp`
(pre-launch, coins can't be bought). Production uses **Flitt**.

Pre-flight before flipping Flitt on:

- [ ] Flitt merchant contract approved; MerchantId + Payment Key obtained.
- [ ] Payment Key / secrets set as Railway variables, NOT in appsettings.
- [ ] `Payments__Flitt__CallbackUrl` reachable from Flitt's servers (the
      server-to-server callback that credits coins).
- [ ] Test purchase done with Flitt's test card first; confirm the callback
      credits the balance and `/payments/result` shows success.
- [ ] Refund/credit path (see Terms §9 "Coins & Lead Access") tested once.

Config:

```
Payments__Provider           = Flitt
Payments__Flitt__MerchantId  = ...
Payments__Flitt__PaymentKey  = ...
Payments__Flitt__ResponseUrl = https://craftnow.ge/payments/result
Payments__Flitt__CallbackUrl = https://api.craftnow.ge/api/v1/payments/webhook
```

(`BogIPay` config remains in appsettings as a dormant alternative but is not the
active provider.)

---

## 9. File retention / cleanup

Uploads live in R2 under `{profiles|jobs|portfolio|verifications}/` prefixes.
There is no automated GC yet. Manual purge once per quarter:

```bash
# List referenced portfolio URLs from the DB
psql "$PROD_CONN" -c "SELECT unnest(regexp_split_to_array(\"PortfolioUrls\", ',')) FROM \"AspNetUsers\""
# Compare against the R2 bucket listing, delete anything unreferenced.
```

Optionally set an R2 **lifecycle rule** to expire objects under a temp prefix
after N days.

---

## 10. Bounce the API

```bash
# Railway: Restart the `api` service from the dashboard (⋯ → Restart),
# or redeploy the latest deployment.

# Docker (local)
docker compose restart api

# Systemd (self-host)
sudo systemctl restart craftnow-api
```

After restart, confirm `/healthz` and `/readyz` are `200`, then spot-check
`/api/v1/craftsmen?page=1&pageSize=1` with a valid JWT.

---

## 11. Backups

- **Local dev**: `docker compose down -v` is destructive — never run in prod.
- **Railway Postgres**: managed backups per the plugin's settings — confirm the
  retention/point-in-time window in the Railway dashboard and set it as high as
  the plan allows before go-live.
- **Manual dump** (ad-hoc before risky migration):

  ```bash
  pg_dump "$PROD_CONN" --format=custom --file=backup-$(date +%Y%m%d-%H%M).dump
  ```

- Store dumps off-platform (e.g. an R2 bucket with versioning, or local
  encrypted storage).

---

## 12. Who to call

| Thing | Owner |
|-------|-------|
| Everything | Nika Kakashvili |
| Payments | Flitt merchant support |
| Domain / DNS | registrar + Cloudflare console |
| Hosting / TLS | Railway (managed certs, auto-renew) |
| File storage | Cloudflare R2 dashboard |

---

## Changelog

- 2026-04 — initial runbook.
- 2026-07 — updated for the Railway + Cloudflare R2 + Brevo + Flitt stack
  (was Azure App Service + Azure Blob + BogIPay).
