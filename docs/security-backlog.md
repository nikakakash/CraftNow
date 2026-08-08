# Security Backlog

Deferred items from the security audit of 2026-07-31. Everything here was **found and
understood**, then consciously postponed — either because it is a multi-day change with
real regression risk, or because it is blocked on something else. None of it is unknown
territory; each entry carries enough detail to start cold.

Fixed in the same pass (not repeated here): refresh-token reuse detection, absolute
session cap, `ClockSkew`, the `GetBookingByIdAsync` ownership footgun, `Skills` element
length, `appsettings.Example.json` token lifetimes, dev Postgres port binding.

---

## ⚠️ Action required — verify by hand

**Railway Postgres public networking.** This cannot be checked from the repository; it is
a dashboard setting.

`docs/deploy-to-railway.md` (§"API environment variables") wires the connection string as
`Host=${{Postgres.PGHOST}}`. Confirm in the Railway dashboard that:

1. The Postgres service has **Public Networking / TCP proxy disabled**, and
2. `PGHOST` resolves to the private `*.railway.internal` domain, **not** `*.proxy.rlwy.net`.

If the TCP proxy is enabled, the production database is reachable from the open internet
with only its password in front of it. `Ssl Mode=Require` is already set, which protects
the connection but does nothing about reachability.

Everything else about the production database is correct — `docker-compose.prod.yml` uses
`expose:` only and never publishes a host port.

---

## 1. Postgres row-level security

**Status:** deferred — blocked on item 4.

**Finding.** There is no RLS anywhere. No `ROW LEVEL SECURITY`, no `CREATE POLICY`. The
only `HasQueryFilter` calls in `ApplicationDbContext.cs` are soft-delete filters, which
are not authorization. Every ownership decision in CraftNow is made in C#.

**Why it was deferred, and the honest priority.** RLS is defense-in-depth here rather than
a primary control. It is essential in architectures where untrusted clients hold database
credentials — the Supabase / PostgREST model, where the browser talks to Postgres and RLS
is the only thing between users. CraftNow's path is browser → Next.js → ASP.NET → Postgres,
and nothing but the API has credentials. The realistic threat RLS mitigates is a future
query that forgets its `WHERE UserId = ...`, which is addressed more cheaply by the
data-access rule now in `.claude/rules/backend.md`.

**Sketch, when it is worth doing.**
- The app currently connects as `craftnow`, which **owns** the tables. Table owners bypass
  RLS. This needs either `ALTER TABLE ... FORCE ROW LEVEL SECURITY` or a separate
  non-owner application role — the role split is the cleaner option.
- Per-request tenant context: a `DbConnection` interceptor issuing
  `SET LOCAL app.user_id = '<guid>'` inside the transaction, read back in policies via
  `current_setting('app.user_id', true)::uuid`.
- A policy per user-owned table (~20 of them). `Bookings` and `JobRequests` have two
  owning parties (customer and craftsman), so their policies are `USING (CustomerId = ...
  OR CraftsmanId = ...)`, not a single-column match.
- Admin paths need a bypass — either a second role or a policy branch on a role claim.
  `AdminService` queries `_db.Bookings` etc. directly and would break immediately otherwise.

**Blocked by:** EF InMemory cannot execute policies, so none of this is verifiable with
the current suite. Item 4 first.

---

## 2. Refresh token in `localStorage` → httpOnly cookie

**Status:** deferred. **Accepted risk** in the meantime — see the note below.

**Finding.** Both the access token and the refresh token live in `localStorage`
(`src/web/src/lib/api.ts:233-258`, `src/web/src/lib/auth-context.tsx:210-212`), readable
by any JavaScript running on the page.

**Sketch.** Move the refresh token to an httpOnly, `Secure`, `SameSite=Strict` cookie;
keep the access token in memory only (not `localStorage`). Requires:
- A cookie-reading variant of `POST /auth/refresh` — the token stops arriving in the body.
- CSRF defence. The cookie now rides along automatically, so `SameSite` alone is not
  enough for a state-changing endpoint; add a double-submit token.
- Rework of `auth-context.tsx` bootstrap, `attemptRefresh`, `getValidAccessToken`, and the
  SignalR negotiate path in `chat-context.tsx`.
- CORS already sets `AllowCredentials()`, so that part is in place.

**Why deferred.** It touches every logged-in flow in the app, and the failure mode of
getting it subtly wrong (users silently logged out, or CSRF hole) is worse than the issue
it fixes.

---

## 3. Tighten CSP — drop `unsafe-inline` / `unsafe-eval`

**Status:** deferred.

**Finding.** `Infrastructure/Startup/UseCraftNowSecurityHeaders.cs:27` ships
`script-src 'self' 'unsafe-inline' 'unsafe-eval'` because Next.js hydration emits inline
and eval-backed bootstrapping. The high-value directives (`frame-ancestors 'none'`,
`object-src 'none'`, `base-uri 'self'`, `form-action 'self'`) are already correct.

**Sketch.** Next.js middleware generating a per-request nonce, threaded into the CSP header
and onto Next's script tags. Documented at
`https://nextjs.org/docs/app/building-your-application/configuring/content-security-policy`.

**Why deferred.** Hydration breakage from a bad nonce setup frequently only appears in
production builds, not `npm run dev`. Needs a careful staged rollout, ideally with
`Content-Security-Policy-Report-Only` first.

---

### Accepted risk: tokens readable by JavaScript

Items 2 and 3 compound each other — `localStorage` tokens plus a permissive `script-src`
means any XSS becomes full account takeover.

Accepting this for now is justified by the fact that **no XSS vector currently exists**:

- No `dangerouslySetInnerHTML` or `innerHTML` anywhere in `src/web`.
- No raw SQL anywhere in the API — no `FromSqlRaw`, `ExecuteSqlRaw`, or
  `FromSqlInterpolated`. EF parameterizes everything.
- `SafeUrlAttribute` rejects `javascript:`, `data:`, `vbscript:`, `file:`, and
  protocol-relative URLs on every user-supplied URL field.
- React escapes by default everywhere else.

**This acceptance expires the moment any of those change.** Adding a rich-text editor, an
HTML email preview, a third-party analytics snippet, or any `dangerouslySetInnerHTML`
promotes items 2 and 3 to urgent.

---

## 4. Testcontainers-Postgres integration tests

**Status:** deferred. **Prerequisite for item 1.**

The suite runs entirely on EF InMemory, which cannot execute `ExecuteUpdateAsync`, raw SQL,
or RLS policies. `RefreshTokenService.RevokeAllForUserAsync` already carries a
load-and-mutate fallback purely so it is testable — a workaround that should not need to
spread further.

Add a Testcontainers-backed fixture for a small set of integration tests: migrations apply
cleanly, `ExecuteUpdateAsync` paths behave, and eventually RLS policies hold.

---

## 5. Expired refresh-token cleanup

**Status:** deferred. Housekeeping, not security.

Rotation inserts a new row every refresh and nothing ever deletes the old ones, so
`RefreshTokens` grows without bound. There is no `IHostedService` / `BackgroundService`
infrastructure in the project yet, so this means adding the first one.

Sketch: a `BackgroundService` on a daily timer deleting rows where
`AbsoluteExpiresAt < now() - 30 days`. Keep recently-expired rows — they are what makes
reuse detection able to recognise a replayed token rather than treating it as unknown.

---

## 6. `AllowedHosts: "*"`

**Status:** deferred. Low severity.

`appsettings.json:19` accepts any `Host` header. Low risk behind Railway's proxy and with
`Cors:AllowedOrigins` already strict, but it is not a restriction. Set it to
`craftnow.ge;www.craftnow.ge;*.up.railway.app` via `AllowedHosts` in the Railway env when
convenient. Verify health checks still pass afterwards — Railway probes them by internal
hostname.

---

## Confirmed healthy (no action)

Recorded so a future audit does not re-litigate them:

- **Secrets.** Only `NEXT_PUBLIC_API_URL` / `NEXT_PUBLIC_SITE_URL` reach the browser, both
  URLs. Tracked `appsettings.json` has every secret slot empty. `Program.cs:28-48` refuses
  to start in non-Development with a `DEV-` JWT key or a known-weak admin password. Git
  history was scanned — `appsettings.Development.json` was committed historically but only
  ever contained placeholders; no live credential has ever been in the repo.
- **Input validation.** All 16 controllers carry `[ApiController]`. Request DTOs are
  annotated; the un-annotated DTOs are all response types. Uploads are magic-byte sniffed
  (`FileContentValidator`), not extension-trusted, and served with
  `Content-Disposition: attachment`. Every paginated endpoint clamps `pageSize`.
- **Payment webhooks.** Flitt signatures verified with
  `CryptographicOperations.FixedTimeEquals` (`FlittGateway.cs:222`) — constant-time.
- **Session revocation.** The `ssv` SecurityStamp claim is re-checked against the database
  every 30s (`AddCraftNowAuth.cs:77-118`), so password change, reset, and ban kill live
  access tokens quickly. This is better than most implementations of the pattern.
- **Rate limiting.** Global 200/min plus named policies: `auth` 5/min, `register` 3/5min,
  `upload` 20/hr, `messaging` 30/min.
