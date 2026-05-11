# CraftNow — Deployment Checklist

Run through this list on every production deploy. The first full deploy is
the longest; subsequent deploys use the bottom half only.

Legend: `[ ]` open, `[x]` done, `[-]` N/A.

---

## One-time infrastructure (only the very first deploy)

- [ ] Azure Resource Group created: `craftnow-rg`.
- [ ] Azure Postgres Flexible Server provisioned with private networking.
- [ ] Azure Storage Account + `uploads` blob container (public-read blobs, or
      private + SAS) — only needed once you swap from `LocalFileStorage`.
- [ ] Azure App Service Plan (Linux, .NET 9 runtime).
- [ ] Azure App Service for API (`craftnow-api`) + staging slot.
- [ ] Vercel project (or Azure Static Web App) for Next.js frontend.
- [ ] Domain in registrar, CNAME to the App Service default hostname.
- [ ] Managed TLS certificate bound to the custom domain.
- [ ] DNS MX / SPF / DKIM set up once real email provider is selected.
- [ ] Log Analytics workspace attached to App Service (Serilog JSON ingests
      directly).
- [ ] Key Vault provisioned; App Service granted `get`/`list` secrets role.

---

## Secrets to set in App Service (production values, NOT committed)

The code maps every secret to a config key like `Section:Key` → env var
`Section__Key`.

- [ ] `ConnectionStrings__DefaultConnection` → Postgres connection string.
- [ ] `Jwt__Key` → 64-byte base64, generated with `openssl rand -base64 64`.
- [ ] `Jwt__Issuer` = `CraftNow`.
- [ ] `Jwt__Audience` = `CraftNow`.
- [ ] `Jwt__AccessTokenMinutes` = `15`.
- [ ] `Jwt__RefreshTokenDays` = `30`.
- [ ] `Admin__Email` → the bootstrap admin email.
- [ ] `Admin__InitialPassword` → strong random; rotate after first login.
- [ ] `Admin__PhoneNumber` → `+995XXXXXXXXX`.
- [ ] `Cors__AllowedOrigins__0` → e.g. `https://craftnow.ge`.
- [ ] `Cors__AllowedOrigins__1` → e.g. `https://www.craftnow.ge`.
- [ ] `FileStorage__Provider` → `Local` until Azure Blob is ready, then
      `AzureBlob`.
- [ ] `FileStorage__AzureBlob__ConnectionString` (when flipped to `AzureBlob`).
- [ ] `FileStorage__AzureBlob__ContainerName` (when flipped to `AzureBlob`).
- [ ] `Email__Provider` → `Smtp` (Brevo is live).
- [ ] `Email__FromAddress`, `Email__FromName`.
- [ ] `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__Username`,
      `Email__Smtp__Password`, `Email__Smtp__UseStartTls`.
- [ ] `Payments__Provider` → `NoOp` until the bank contract is signed.
- [ ] `Payments__BogIPay__ClientId`, `Payments__BogIPay__ClientSecret`,
      `Payments__BogIPay__WebhookSecret` (when BogIPay is enabled).

See `docs/env-vars.md` for the full reference with defaults and descriptions.

**No secret is ever committed to git.** Verify with:

```bash
git log -p | grep -iE "password|secret|key|connection" | grep -v "example\|test"
```

---

## Pre-flight (every deploy)

- [ ] On a clean clone: `dotnet restore && dotnet build` → `Build succeeded. 0 Warning(s) 0 Error(s)`.
- [ ] `dotnet test tests/CraftNow.API.Tests` → all green.
- [ ] `npm --prefix src/web ci && npm --prefix src/web run build` → green.
- [ ] `npm --prefix src/web run lint` → clean.
- [ ] `docker build src/CraftNow.API` → succeeds, final image < 300 MB.
- [ ] GitHub Actions CI green on the exact commit being shipped.
- [ ] No `TODO(azure)` / `TODO(smtp)` / `TODO(bog)` left unfinished for the
      services you are enabling this release.
- [ ] EF migrations reviewed (`dotnet ef migrations list`) — no surprise DDL.
- [ ] `docs/runbook.md` entries up to date.

---

## Database

- [ ] `pg_dump` taken of prod (stored in a separate Storage Account).
- [ ] `dotnet ef database update --connection "$PROD_CONN"` applied.
- [ ] `SELECT now();` works through the app's connection string.
- [ ] Seed admin user exists and is in the `Admin` role.

---

## API deploy

- [ ] Zip published (`dotnet publish -c Release -o publish`) or Docker image
      pushed.
- [ ] App Service swap: staging slot warmed, then swap with production.
- [ ] `GET https://api.craftnow.ge/healthz` → `200 Healthy`.
- [ ] `GET https://api.craftnow.ge/readyz` → `200 Healthy`.
- [ ] `GET https://api.craftnow.ge/swagger` → 404 in prod (Swagger is
      dev-only — confirm you didn't accidentally enable it).
- [ ] Log stream shows `Starting CraftNow.API (Production)` and no
      `Fatal`/`Error` entries during the first 60 s.

---

## Frontend deploy

- [ ] `NEXT_PUBLIC_API_URL` set to the API's public HTTPS URL.
- [ ] Build passes on Vercel / Static Web App.
- [ ] First request to `/` returns 200 with no `mixed content` warnings in
      DevTools → Network.
- [ ] Georgian characters render correctly (no `�`).

---

## Smoke tests (see `docs/smoke-test-checklist.md`)

- [ ] Register → email printed to log (or real inbox if SMTP is live).
- [ ] Login.
- [ ] Browse `/craftsmen`, click through to a profile.
- [ ] Create a direct booking.
- [ ] Post a job request, place a bid from another account, accept it.
- [ ] Leave a review.
- [ ] Send a chat message; open the app in a second browser and see the
      message arrive without refresh.
- [ ] Admin panel reachable at `/admin`, audit log records at least one row.
- [ ] Forgot-password flow completes without a 500.

---

## Post-deploy

- [ ] Announce in Slack / Telegram / wherever the team lives.
- [ ] Monitor logs for 30 minutes.
- [ ] Rotate admin password if this was the first deploy.
- [ ] Flip `MustChangePassword` on the seeded admin once rotated.
- [ ] Schedule the next deploy (don't deploy on Friday afternoons).
