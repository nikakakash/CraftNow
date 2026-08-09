# CraftNow — Project Guide for Claude

<!-- Convention-standard explicit imports so the rules load regardless of harness auto-discovery. -->
@.claude/rules/backend.md
@.claude/rules/frontend.md
@.claude/rules/testing.md

## Workflow
**Every prompt must start in plan mode.** Outline approach, list files, identify risks, get approval before writing code.

## What Is CraftNow
Craftsman booking marketplace for the Georgian market (Tbilisi). Georgian (ქართული) primary, English secondary. Currency: GEL (₾). Phone: +995 + 9 digits.

## Commands
```bash
docker compose up -d                          # PostgreSQL
dotnet run --project src/CraftNow.API         # API :5000
cd src/web && npm run dev                     # Frontend :3000
dotnet test tests/CraftNow.API.Tests          # 524 tests
cd src/web && npm run build                   # Frontend build
```

## Key Decisions
- **Auth contract:** Short-lived JWT (15 min, `ClockSkew` 30s) + rotating refresh. Refresh has **two** clocks: 30-day sliding idle (`Jwt:RefreshTokenDays`, pushed forward on every rotation) and a 90-day absolute cap (`Jwt:RefreshTokenAbsoluteDays`, set at login and **inherited unchanged** by every rotation — never extend it, that cap is the only thing bounding total session age). Replaying an already-rotated token inside a 60s grace window (`Jwt:RefreshTokenGraceSeconds`) just issues a fresh token — that is a dropped response, not an attack; past the window it is treated as theft and **every** session for that user is revoked. `ssv` claim = SecurityStamp; on password change/reset/ban all refresh tokens are revoked and access tokens die within ~30s. Changing auth? Read `AuthService.cs` + `RefreshTokenService.cs` + `auth-context.tsx` first.
- **Authorization is application-layer only.** There is no Postgres RLS — a query that forgets its user scoping returns everyone's data. See the Data access rule in `.claude/rules/backend.md`.
- **Security:** deferred items, accepted risks, and what was already verified healthy live in `docs/security-backlog.md`. Read it before starting security work so you don't re-audit settled ground.
- **Stress testing:** `docs/stress-test.md` — hostile-input corpus, horizontal-overflow sweep, money/auth concurrency races. All zero-dependency Node in `tests/stress/`, localhost-only. Any element rendering user-submitted text needs `.ugc-text` (see `.claude/rules/frontend.md`) — a 2000-char unbroken description scrolled the whole `/jobs` page sideways once already.
- **State machines:** Booking/JobRequest status transitions go through `Infrastructure/StateMachines.cs` via `CanTransition()`. Never set status directly.
- **Coins:** craftsmen are charged **when they accept a client's offer or direct booking** — browsing and applying are free. Cost is budget-tiered (2/3/4/6) in `CreditService.CalculateUnlockCost` and served **per job** on `JobRequestDto.AcceptCost` — never hardcode or configure a flat accept cost, that bug already shipped once. `Credits:FreeStage=true` makes the whole system dormant. Model + known inconsistencies: `docs/monetization-roadmap.md` — update it in the same commit as any pricing change.
- **Editorial redesign:** Aesop × Cereal × The Row aesthetic. CSS vars in `globals.css`, editorial components in `components/editorial/`. See `.claude/rules/frontend.md`.
- **i18n:** Custom `t('key')` system. Dicts in `lib/i18n/dicts/{ka,en,ru}.ts`. Any UI text must be translated in ALL THREE dicts — never rely on the ru→en fallthrough. See `.claude/rules/frontend.md`.
- **Secrets:** `appsettings.Development.json` is gitignored. Admin seed password via `dotnet user-secrets`. See `docs/env-vars.md`.

## Don'ts
- No git worktrees — work directly on branches. No hardcoded Georgian/Russian — use `t('key')`. No imports from `cn/` — legacy prototypes only.

## Skills
- `/add-trade` — walks through all locations to update when adding a new TradeType
- `/add-translations` — adds i18n keys to ALL THREE dicts (ka + en + ru)
- `/sync-i18n` — checks every i18n key exists in all three dicts (ka/en/ru); report-only, CI-friendly (`npm run i18n:check`)
- `/add-migration` — EF entity change → migration + mandatory test updates
- `/verify-build` — runs tests + frontend build together
