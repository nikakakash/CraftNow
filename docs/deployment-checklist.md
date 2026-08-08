# CraftNow — Deployment Checklist

Run through this list on every production deploy. The first full deploy is
the longest; subsequent deploys use the bottom half only.

**Stack:** API + Next.js frontend on **Railway**, **Railway managed Postgres**,
file storage on **Cloudflare R2**, email via **Brevo** (SMTP), payments via
**Flitt**. See `docs/deploy-to-railway.md` for the step-by-step first-time setup
and `docs/env-vars.md` for the full env-var reference.

Legend: `[ ]` open, `[x]` done, `[-]` N/A.

---

## One-time infrastructure (only the very first deploy)

- [ ] Railway project created with two services: **api** (from `src/CraftNow.API`)
      and **web** (from `src/web`).
- [ ] Railway **Postgres** plugin provisioned (managed, with backups).
- [ ] Cloudflare **R2** bucket `craftnow-uploads` created; public access via the
      `cdn.craftnow.ge` custom domain (or an R2.dev URL) — only needed once you
      swap `FileStorage__Provider` from `Local` to `R2`.
- [ ] R2 API token (Access Key ID + Secret) created with object read/write on
      the bucket.
- [ ] Custom domains added in Railway: `craftnow.ge` / `www.craftnow.ge` (web)
      and `api.craftnow.ge` (api); DNS records pointed per Railway's instructions.
- [ ] TLS certificates issued by Railway for each custom domain.
- [ ] Brevo account verified; DNS **SPF / DKIM** records added for the sending
      domain so transactional mail isn't spam-filtered.
- [ ] Flitt merchant account approved; MerchantId + Payment Key obtained.

---

## Secrets to set in Railway (production values, NOT committed)

The code maps every secret to a config key like `Section:Key` → env var
`Section__Key`.

- [ ] `ConnectionStrings__DefaultConnection` → Railway Postgres connection string
      (Railway can inject this via a service reference).
- [ ] `Jwt__Key` → 64-byte base64, generated with `openssl rand -base64 64`.
- [ ] `Jwt__Issuer` = `CraftNow`.
- [ ] `Jwt__Audience` = `CraftNow`.
- [ ] `Jwt__AccessTokenMinutes` = `15`.
- [ ] `Jwt__RefreshTokenDays` = `30` (idle timeout, slides on every rotation).
- [ ] `Jwt__RefreshTokenAbsoluteDays` = `90` (hard session cap; omit to accept the default).
- [ ] `Jwt__RefreshTokenGraceSeconds` = `60` (rotation overlap; omit to accept the default).
- [ ] **Postgres public networking is OFF** — confirm in the Railway dashboard that the
      Postgres service exposes no TCP proxy and that `PGHOST` resolves to
      `*.railway.internal`, not `*.proxy.rlwy.net`. See `docs/security-backlog.md`.
- [ ] `Admin__Email` → the bootstrap admin email.
- [ ] `Admin__InitialPassword` → strong random; rotate after first login.
- [ ] `Admin__PhoneNumber` → `+995XXXXXXXXX`.
- [ ] `Cors__AllowedOrigins__0` → `https://craftnow.ge`.
- [ ] `Cors__AllowedOrigins__1` → `https://www.craftnow.ge`.
- [ ] `FileStorage__Provider` → `R2` (`Local` only writes to the container's
      ephemeral disk — never use it in production).
- [ ] `FileStorage__R2__AccessKeyId`, `FileStorage__R2__SecretAccessKey`
      (AccountId, Bucket, and PublicBaseUrl are already in `appsettings.json`).
- [ ] `Email__Provider` → `Smtp` (Brevo is live).
- [ ] `Email__FromAddress`, `Email__FromName`.
- [ ] `Email__Smtp__Host` (`smtp-relay.brevo.com`), `Email__Smtp__Port` (`587`),
      `Email__Smtp__Username`, `Email__Smtp__Password`, `Email__Smtp__UseStartTls`.
- [ ] `Payments__Provider` → `Flitt` (`NoOp` only for pre-launch testing).
- [ ] `Payments__Flitt__MerchantId`, `Payments__Flitt__PaymentKey`,
      `Payments__Flitt__ResponseUrl` (`https://craftnow.ge/payments/result`) and
      `Payments__Flitt__CallbackUrl` — the **public API** host + `/api/v1/payments/webhook`.
      Use the custom domain (`https://api.craftnow.ge/...`) if one is attached,
      otherwise the Railway-generated domain
      (`https://craftnow-production.up.railway.app/...`). Flitt calls it
      server-to-server, so it must be reachable from the public internet.

See `docs/env-vars.md` for the full reference with defaults and descriptions.

**No secret is ever committed to git.** Verify with:

```bash
git log -p | grep -iE "password|secret|key|connection" | grep -v "example\|test"
```

---

## Pre-flight (every deploy)

- [ ] On a clean clone: `dotnet restore && dotnet build` → `Build succeeded. 0 Error(s)`.
- [ ] `dotnet test tests/CraftNow.API.Tests` → all green (524 tests).
- [ ] `npm --prefix src/web ci && npm --prefix src/web run build` → green.
- [ ] `npx --prefix src/web tsc --noEmit` → no type errors. (Next 16 no longer
      runs the linter during `next build` — run typecheck/lint separately.)
- [ ] `npm --prefix src/web run i18n:check` → ka/en/ru at full parity.
- [ ] GitHub Actions CI green on the exact commit being shipped.
- [ ] No `TODO(flitt)` / `TODO(smtp)` left unfinished for the services you are
      enabling this release.
- [ ] EF migrations reviewed (`dotnet ef migrations list`) — no surprise DDL.
- [ ] `docs/runbook.md` entries up to date.

---

## Database

- [ ] `pg_dump` taken of prod (stored off-platform).
- [ ] `dotnet ef database update --connection "$PROD_CONN"` applied.
- [ ] `SELECT now();` works through the app's connection string.
- [ ] Seed admin user exists and is in the `Admin` role.

---

## API deploy (Railway `api` service)

- [ ] Push to the deploy branch → Railway builds the Dockerfile / Nixpacks image.
- [ ] `GET https://api.craftnow.ge/healthz` → `200 Healthy`.
- [ ] `GET https://api.craftnow.ge/readyz` → `200 Healthy`.
- [ ] `GET https://api.craftnow.ge/swagger` → 404 in prod (Swagger is dev-only).
- [ ] Deploy logs show `Starting CraftNow.API (Production)` and no
      `Fatal`/`Error` entries during the first 60 s.

---

## Frontend deploy (Railway `web` service)

- [ ] `NEXT_PUBLIC_API_URL` set to the API's public HTTPS URL.
- [ ] `NEXT_PUBLIC_SITE_URL` = `https://craftnow.ge` (used by sitemap/robots/canonicals).
- [ ] Build passes on Railway.
- [ ] First request to `/` returns 200 with no `mixed content` warnings.
- [ ] Georgian characters render correctly (no `�`).
- [ ] Spot-check SSR: `curl https://craftnow.ge/craftsmen` returns a real `<h1>`
      and a Georgian `<title>` (not an empty shell).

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
- [ ] Buy coins via Flitt (test card) → return to `/payments/result` → balance
      updates. (Only once `Payments__Provider = Flitt`.)
- [ ] Admin panel reachable at `/admin`, audit log records at least one row.
- [ ] Forgot-password flow completes without a 500.

---

## Post-deploy

- [ ] Announce in the team channel.
- [ ] Monitor logs for 30 minutes.
- [ ] Rotate admin password if this was the first deploy.
- [ ] Flip `MustChangePassword` on the seeded admin once rotated.
- [ ] Schedule the next deploy (don't deploy on Friday afternoons).
