# Session Handover — 2026-05-14

> ## 🗄️ HISTORICAL — superseded. Do not treat "Current State" below as current.
>
> This is a point-in-time handover from **2026-05-14**, kept for context on how the
> coin system arrived. Much of it is now wrong:
>
> | This doc says | Reality (verified 2026-08-08) |
> |---------------|-------------------------------|
> | `Credits:FreeStage = true` | `false` — coins are live |
> | Pay-per-lead: craftsmen unlock jobs to bid | Charge **on accepting a client's offer**; applying is free. `UnlockJobAsync` is vestigial |
> | Packs: Starter 5/₾15, Standard 15/₾35, Pro 30/₾60 | Starter 15/₾20, Standard 45/₾55, Pro 100/₾110 |
> | Payment gateway: BOG (Bank of Georgia) | **Flitt** is the go-live gateway; BOG/TBC are dormant |
> | 367 tests passing | 513 tests passing |
> | Branch `main`, no uncommitted changes | Long since moved on |
>
> **Current, maintained sources:** `docs/monetization-roadmap.md` (the coin model),
> `docs/deploy-to-railway.md` + `docs/deployment-checklist.md` (deployment),
> `docs/security-backlog.md` (security posture), `CLAUDE.md` (conventions).

## What Was Done This Session

### 1. Russian Language — Full Implementation ✅
**Commit:** `c6b02ab` — "added russian language"

Rewrote `src/web/src/lib/i18n/dicts/ru.ts` from ~265 lines to ~1097 lines, matching the full structure of `en.ts`. Every key in the English dictionary now has a Russian equivalent. The i18n system falls through `ru → en` for any missing keys.

**Files changed:**
- `src/web/src/lib/i18n/dicts/ru.ts` — full rewrite (1041 net new lines)
- `src/web/src/app/page.tsx` — fixed mismatched service image URLs
- `src/web/src/app/services/ServicesPageClient.tsx` — fixed mismatched service image URLs

### 2. Monetization Roadmap + Free Stage Implementation ✅
**Commit:** `a4ab28b` — "monotization plan added"

Two-part deliverable:

#### A. Business Strategy Document
Created `docs/monetization-roadmap.md` — comprehensive 3-phase monetization plan:
- **Phase 1 (Free):** Build supply, all jobs unlocked for free, credit infrastructure stays dormant
- **Phase 2 (Leads/Credits):** Pay-per-lead model using existing credit packs (Starter 5/₾15, Standard 15/₾35, Pro 30/₾60)
- **Phase 3 (Subscriptions):** Monthly plans with credit bundles + perks
- Includes transition triggers, KPIs, risk mitigation, and pricing structure

#### B. Free Stage Code Changes
Single config flag `Credits:FreeStage` in `appsettings.json`. When `true`, the entire credit system is dormant — all jobs are unlocked for all craftsmen, unlock cost is 0, no credits are deducted. Flip to `false` to activate Phase 2.

**Backend files (14 total in commit):**

| File | Change |
|------|--------|
| `src/CraftNow.API/appsettings.json` | Added `"Credits": { "FreeStage": true }` |
| `src/CraftNow.API/Services/ICreditService.cs` | Added `bool IsFreeStage { get; }` property to interface |
| `src/CraftNow.API/Services/CreditService.cs` | Injected `IConfiguration`, reads `Credits:FreeStage`. Bypass logic in: `IsJobUnlockedAsync()` → returns `true`, `GetUnlockedJobIdsAsync()` → returns all IDs, `CalculateUnlockCost()` → returns `0`, `UnlockJobAsync()` → creates record with 0 cost, `GetBalanceAsync()` → includes `FreeStage` flag in response |
| `src/CraftNow.API/Models/DTOs/Credits/CreditBalanceDto.cs` | Added `public bool FreeStage { get; set; }` |
| `tests/CraftNow.API.Tests/Services/CreditServiceTests.cs` | Fixed `CreateSut` to pass `IConfiguration`, added 6 free-stage tests |
| `tests/CraftNow.API.Tests/Helpers/TestDoubles.cs` | Added `IsFreeStage` mock setup to `NoOpCreditService()` |

**Frontend files:**

| File | Change |
|------|--------|
| `src/web/src/lib/types/credit.ts` | Added `freeStage?: boolean` to `CreditBalanceDto` type |
| `src/web/src/app/jobs/JobsPageClient.tsx` | Hides credit balance chip when `freeStage` is true |
| `src/web/src/components/layout/Navbar.tsx` | Hides credit balance chip when `freeStage` is true |
| `src/web/src/components/dashboard/CraftsmanCreditsTab.tsx` | Shows "Everything is free during early access" banner with Gift icon instead of purchase UI when `freeStage` is true |
| `src/web/src/lib/i18n/dicts/en.ts` | Added `freeStageTitle` and `freeStageDesc` keys |
| `src/web/src/lib/i18n/dicts/ka.ts` | Added Georgian free stage keys |
| `src/web/src/lib/i18n/dicts/ru.ts` | Added Russian free stage keys |

---

## Current State

### Git
- **Branch:** `main`
- **Remote:** Up to date with `origin/main`
- **Uncommitted changes:** None (one untracked upload file: `uploads/jobs/06950161-...png` — user-uploaded image, not code)
- **Latest commits:**
  ```
  a4ab28b monotization plan added
  c6b02ab added russian language
  29dda20 new Admin logic
  c5ce523 UI bug fixes
  9932313 added accout deletion, per-page SEO, cookie consent, reset/forget password flow, integrated brevo
  ```

### Build Status
- **Backend tests:** 367 passed, 0 failed (up from 354 baseline)
- **Frontend build:** Compiles successfully, all 33 routes generated
- **No known broken state**

### Config Flag
`Credits:FreeStage` is currently set to `true` in `appsettings.json`. When Nika is ready for Phase 2 (paid leads), flip to `false` — all existing credit infrastructure activates automatically.

---

## Architecture Quick Reference

### How Free Stage Works
```
appsettings.json: Credits.FreeStage = true
         ↓
CreditService reads IConfiguration
         ↓
IsFreeStage property = true
         ↓
IsJobUnlockedAsync() → always true     (jobs page shows full details)
GetUnlockedJobIdsAsync() → all IDs     (batch unlock check passes)
CalculateUnlockCost() → 0              (UI shows 0 credits needed)
UnlockJobAsync() → creates record, 0 cost deducted
GetBalanceAsync() → includes FreeStage=true in DTO
         ↓
Frontend reads freeStage flag → hides credit chips, shows free banner
```

No changes were needed in `JobRequestService` or bid placement — `IsJobUnlockedAsync()` returning `true` cascades through all existing code paths naturally.

### Key Service Relationships
- `CreditService` depends on: `ApplicationDbContext`, `IPaymentGateway`, `ILogger<CreditService>`, `IConfiguration`
- `JobRequestService` calls `ICreditService.IsJobUnlockedAsync()` when mapping job DTOs
- `BidService` calls `ICreditService.IsJobUnlockedAsync()` as a gate before allowing bid placement
- Payment gateway: `IPaymentGateway` interface with `NoOpPaymentGateway` for dev/test, real BOG implementation for production

### Test Infrastructure
- `TestDbContextFactory.Create()` — fresh InMemory DbContext per test
- `TestDataSeeder.CreateCraftsman()` / `CreateCustomer()` — pre-built users
- `CreditServiceTests.CreateSut(db, gateway?, freeStage?)` — builds a real `CreditService` with in-memory config
- `TestDoubles.NoOpCreditService(allUnlocked)` — mock `ICreditService` for use in other service tests

---

## Pending / Future Work

### No Incomplete Tasks
All requested work was completed and verified. Nothing is half-done or broken.

### Potential Next Steps (not requested yet)
1. **Deploy:** Push to production with `FreeStage: true`
2. **Phase 2 activation:** When ready, set `Credits:FreeStage: false` in production config
3. **Payment gateway integration:** BOG (Bank of Georgia) gateway for real credit purchases
4. **Subscription model (Phase 3):** Monthly plans — design referenced in `docs/monetization-roadmap.md`
5. **Admin panel:** Existing admin has user management + credit granting. May need analytics dashboard for Phase 2 metrics

### Known Non-Issues
- Untracked file `uploads/jobs/06950161-...png` is a user-uploaded image, not code — safe to ignore
- `appsettings.Development.json` is gitignored (contains local secrets)
- The commit message has a typo: "monotization" instead of "monetization" — cosmetic only

---

## Project Essentials for New Agent

- **CLAUDE.md** and rules in `.claude/rules/` are mandatory reading — they define workflow, conventions, and don'ts
- **Every prompt must start in plan mode** per CLAUDE.md
- **No git worktrees** — work directly on branches
- **Test-update mandate** — every backend change must include test updates
- **i18n:** Never hardcode Georgian/Russian, use `t('key')` with dicts in `lib/i18n/dicts/{ka,en,ru}.ts`
- **Editorial design system:** Cream/stone palette, amber accents, CSS vars, no box shadows on cards, no glassmorphism
- **Currency:** GEL (₾), phone format: +995 + 9 digits
- **State machines:** Booking/JobRequest transitions go through `Infrastructure/StateMachines.cs` — never set status directly
