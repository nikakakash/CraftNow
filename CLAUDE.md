# CraftNow — Project Guide for Claude

## Workflow
**Every prompt must start in plan mode.** Outline approach, list files, identify risks, get approval before writing code.

## What Is CraftNow
Craftsman booking marketplace for the Georgian market (Tbilisi). Georgian (ქართული) primary, English secondary. Currency: GEL (₾). Phone: +995 + 9 digits.

## Commands
```bash
docker compose up -d                          # PostgreSQL
dotnet run --project src/CraftNow.API         # API :5000
cd src/web && npm run dev                     # Frontend :3000
dotnet test tests/CraftNow.API.Tests          # 354 tests
cd src/web && npm run build                   # Frontend build
```

## Key Decisions
- **Auth contract:** Short-lived JWT (60 min) + rotating refresh (30 day). `ssv` claim = SecurityStamp. Changing auth? Read `AuthService.cs` + `auth-context.tsx` first.
- **State machines:** Booking/JobRequest status transitions go through `Infrastructure/StateMachines.cs` via `CanTransition()`. Never set status directly.
- **Editorial redesign:** Aesop × Cereal × The Row aesthetic. CSS vars in `globals.css`, editorial components in `components/editorial/`. See `.claude/rules/frontend.md`.
- **i18n:** Custom `t('key')` system. Dicts in `lib/i18n/dicts/{ka,en}.ts`. Russian falls through to English.
- **Secrets:** `appsettings.Development.json` is gitignored. Admin seed password via `dotnet user-secrets`. See `docs/env-vars.md`.

## Don'ts
- No git worktrees — work directly on branches. No hardcoded Georgian/Russian — use `t('key')`. No imports from `cn/` — legacy prototypes only.

## Skills
- `/add-trade` — walks through all locations to update when adding a new TradeType
- `/add-translations` — adds i18n keys to ka + en dicts
- `/verify-build` — runs tests + frontend build together
