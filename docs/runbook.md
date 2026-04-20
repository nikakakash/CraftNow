# CraftNow — Operations Runbook

Every emergency / operational procedure for CraftNow. Lives with the code so
it stays in sync. All Azure-specific commands use placeholder names
(`craftnow-api`, `craftnow-db`) — substitute the actual resource names once
you have them provisioned.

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
| Logs | `stdout` (Azure Log Stream) or `logs/craftnow-*.log` | One JSON line per request, no repeating `Fatal` |
| Frontend | `GET /` | SSR renders, no 5xx |

If `/readyz` fails but `/healthz` succeeds → database problem, jump to §5.

---

## 2. Rotate the JWT signing key

Never reuse a leaked key. Rotating invalidates every existing access token
(users need to sign in again) but **not** refresh tokens — those are
cryptographically independent.

1. Generate a new 64-byte key:

   ```bash
   openssl rand -base64 64
   ```

2. Update the secret in Azure App Service (or wherever the API runs):

   ```bash
   az webapp config appsettings set \
     --resource-group craftnow-rg \
     --name craftnow-api \
     --settings Jwt__Key="<new-key>"
   ```

3. Restart the API. Clients holding old access tokens will get 401 on
   the next request and silently refresh via `/auth/refresh`.

4. **If the key was leaked**, also run:

   ```sql
   UPDATE "RefreshTokens" SET "RevokedAt" = now() WHERE "RevokedAt" IS NULL;
   ```

   to force every user to re-login.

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

The `BanEnforcementMiddleware` caches ban status for 30 seconds — expect up to
a 30s grace period before API calls start returning 401. To make it immediate,
bounce the API.

---

## 5. Database outage / migration rollback

### Detecting

- `/readyz` returns `503`.
- Logs full of `Npgsql.PostgresException` or connection-refused errors.

### Postgres container / server down

```bash
# Local / Docker
docker compose ps
docker compose up -d db          # restart DB only
docker compose logs -f db        # tail

# Azure Database for PostgreSQL
az postgres flexible-server list -o table
az postgres flexible-server restart --resource-group craftnow-rg --name craftnow-db
```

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

## 6. Storage — swap local → Azure Blob

When you are ready:

1. Provision a Storage Account + private container named `uploads`.
2. In Azure App Service config:

   ```
   FileStorage__Provider            = AzureBlob
   FileStorage__AzureConnectionString = <connection string>
   FileStorage__AzureContainerName    = uploads
   ```

3. Finish the `TODO(azure)` method bodies in
   [`AzureBlobFileStorage.cs`](../src/CraftNow.API/Infrastructure/Storage/AzureBlobFileStorage.cs).
4. Deploy. Old links to `wwwroot/uploads/*` on the previous host will 404 —
   migrate existing files separately with `azcopy sync`.

---

## 7. Email — swap console → SMTP

1. Pick a provider (Azure Communication Services, Brevo, SendGrid — all have
   SMTP endpoints that match the existing `SmtpEmailSender` stub).
2. Set:

   ```
   Email__Provider = Smtp
   Email__SmtpHost = smtp.brevo.com
   Email__SmtpPort = 587
   Email__SmtpUser = ...
   Email__SmtpPassword = ...
   Email__FromAddress = no-reply@craftnow.ge
   Email__FromName    = CraftNow
   ```

3. Finish the `TODO(smtp)` body in
   [`SmtpEmailSender.cs`](../src/CraftNow.API/Infrastructure/Email/SmtpEmailSender.cs).
4. Send a test email via the "forgot password" flow with a real inbox before
   switching DNS / SPF / DKIM.

---

## 8. Payments — activate BOG / TBC

Both `BogIPayGateway` and `TbcPayGateway` are skeletal with TODO markers.
The live gateway is selected via `Payments:Provider`; default is `NoOp`
(bookings are "pay in person").

Pre-flight before flipping a real provider on:

- [ ] Merchant contract signed with the bank.
- [ ] Webhook signing secret stored in Key Vault, NOT appsettings.
- [ ] `/api/v1/payments/webhook/*` endpoints reachable from the bank's IP
      range (whitelist in WAF).
- [ ] Test purchases done in the bank's sandbox URL first.
- [ ] Refund flow tested on at least one sandbox booking.

Once green:

```
Payments__Provider = BogIPay    # or TbcPay
Payments__MerchantId = ...
Payments__ApiKey = ...
Payments__WebhookSecret = ...
```

---

## 9. File retention / cleanup

The API writes to `wwwroot/uploads/{profiles|jobs|portfolio|verifications}`.
There is no automated GC yet. Manual purge once per quarter:

```bash
# Orphaned profile images (no matching user with that URL)
psql "$PROD_CONN" -c "SELECT unnest(regexp_split_to_array(\"PortfolioUrls\", ',')) FROM \"AspNetUsers\""
# Compare against filesystem, delete anything unreferenced.
```

When migrated to Azure Blob, set a Lifecycle Management rule on the
container to auto-move blobs older than 180 days to Cool tier.

---

## 10. Bounce the API

```bash
# Azure App Service
az webapp restart --resource-group craftnow-rg --name craftnow-api

# Docker
docker compose restart api

# Systemd
sudo systemctl restart craftnow-api
```

After restart, confirm `/healthz` and `/readyz` are `200`, then spot-check
`/api/v1/craftsmen?page=1&pageSize=1` with a valid JWT.

---

## 11. Backups

- **Local dev**: `docker compose down -v` is destructive — never run in prod.
- **Azure Postgres Flexible**: automatic backups with 7-day point-in-time
  recovery; configure 35-day retention once you go live.
- **Manual dump** (ad-hoc before risky migration):

  ```bash
  pg_dump "$PROD_CONN" --format=custom --file=backup-$(date +%Y%m%d-%H%M).dump
  ```

- Store dumps in a separate Azure Storage Account with soft-delete enabled.

---

## 12. Who to call

| Thing | Owner |
|-------|-------|
| Everything | Nika Kakashvili |
| Payments contract | Bank of Georgia / TBC merchant rep (TBD) |
| Domain / DNS | registrar console |
| TLS certs | Azure App Service managed cert (auto-renew) |

---

## Changelog

- 2026-04 — initial runbook.
