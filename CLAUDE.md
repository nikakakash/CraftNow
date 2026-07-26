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
dotnet test tests/CraftNow.API.Tests          # 494 tests
cd src/web && npm run build                   # Frontend build
```

## Key Decisions
- **Auth contract:** Short-lived JWT (15 min) + rotating refresh (30 day, sliding — no absolute cap). `ssv` claim = SecurityStamp; on password change/reset/ban all refresh tokens are revoked and access tokens die within ~30s. Changing auth? Read `AuthService.cs` + `auth-context.tsx` first.
- **State machines:** Booking/JobRequest status transitions go through `Infrastructure/StateMachines.cs` via `CanTransition()`. Never set status directly.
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
