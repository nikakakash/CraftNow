# CraftNow — Project Guide for Claude

## What Is CraftNow

CraftNow is a craftsman booking marketplace for the Georgian market (Tbilisi). Customers find and book craftsmen (plumbers, electricians, carpenters, etc.) through a guided service flow. Think Thumbtack/TaskRabbit localized for Georgia.

**Owner:** Nika Kakashvili — experienced C#/.NET developer based in Tbilisi. Zero budget startup.

**Target market:** Georgia, primarily Tbilisi. Georgian language (ქართული) primary, English secondary.

**Currency:** GEL (₾). Phone format: +995 followed by 9 digits.

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Backend | .NET 9 Web API (ASP.NET Core) |
| Frontend | Next.js 16 + TypeScript + Tailwind CSS v4 |
| Database | PostgreSQL 16 (via Docker Compose) |
| ORM | Entity Framework Core 9 |
| Auth | ASP.NET Identity + short-lived JWT (60-min access) + rotating refresh token (30-day) |
| Real-time | SignalR (WebSocket chat) |
| API Docs | Swagger (Swashbuckle 6.9.0) |
| Testing | xUnit + FluentAssertions + Moq + EF InMemory |
| i18n | Custom React Context + translation dictionary (no library) |

---

## Project Structure

```
CraftNow/
├── src/
│   ├── CraftNow.API/              # Backend API
│   │   ├── Controllers/V1/        # REST endpoints
│   │   ├── Hubs/                   # SignalR ChatHub
│   │   ├── Models/
│   │   │   ├── Entities/           # EF Core entities
│   │   │   ├── Enums/              # TradeType, BookingStatus, etc.
│   │   │   └── DTOs/               # Request/response objects
│   │   ├── Services/               # Business logic layer
│   │   ├── Data/                   # ApplicationDbContext
│   │   ├── Migrations/             # EF Core migrations
│   │   ├── Properties/             # launchSettings.json
│   │   └── wwwroot/uploads/        # File storage (profiles/, jobs/, portfolio/, verifications/)
│   └── web/                        # Frontend (Next.js)
│       └── src/
│           ├── app/                # Pages (App Router)
│           │   ├── admin/          # Admin panel (/admin/*)
│           │   ├── auth/           # Login, Register
│           │   ├── craftsmen/      # Browse, Profile
│           │   ├── dashboard/      # User dashboard
│           │   ├── favorites/      # Saved craftsmen
│           │   ├── jobs/           # Browse jobs, Post job
│           │   ├── messages/       # Real-time chat
│           │   ├── services/       # Guided service flow
│           │   ├── settings/       # User settings
│           │   └── (about, faq, contact, terms, privacy)
│           ├── components/
│           │   ├── layout/         # Navbar, Footer, MobileMenu
│           │   ├── ui/             # Button, Input, GlassCard, Modal, etc.
│           │   ├── craftsmen/      # CraftsmanCard, TradeFilter, BookingForm
│           │   ├── jobs/           # JobRequestCard, BidCard, BidForm
│           │   ├── dashboard/      # BookingRow, JobRequestRow, StatsOverview
│           │   └── services/       # ServiceRequestForm
│           └── lib/
│               ├── api.ts          # Centralized API client
│               ├── types.ts        # TypeScript interfaces + enums
│               ├── constants.ts    # Trade labels, status colors, etc.
│               ├── subcategories.ts # Static subcategory catalog (per-trade, with Tbilisi GEL price ranges)
│               ├── utils.ts        # formatGEL, timeAgo, imageUrl, etc.
│               ├── auth-context.tsx # JWT auth context
│               ├── chat-context.tsx # SignalR messaging context
│               └── i18n/           # Bilingual translations (ka/en)
├── tests/
│   └── CraftNow.API.Tests/        # 222 unit tests
├── docker-compose.yml              # PostgreSQL 16
└── CLAUDE.md                       # This file
```

---

## How to Run

### Prerequisites
- .NET 9 SDK
- Node.js 21+
- Docker Desktop (for PostgreSQL)
- dotnet-ef tool (`dotnet tool install --global dotnet-ef`)

### Start Everything
```bash
# 1. Start PostgreSQL
docker compose up -d

# 2. Apply migrations (if needed)
cd src/CraftNow.API
dotnet ef database update

# 3. (First-time setup only) Set the admin seed password via user-secrets.
#    appsettings.Development.json is gitignored and NOT checked in — this
#    password lives only on your machine. Pick anything ≥6 chars, mixed.
cd src/CraftNow.API
dotnet user-secrets set "Admin:InitialPassword" "<your-dev-password>"

# 4. Start API (port 5000)
cd ../..
dotnet run --project src/CraftNow.API

# 5. Start frontend (port 3000) — in a new terminal
cd src/web
npm run dev
```

### Secrets & local dev setup

`appsettings.Development.json` is **gitignored** (was untracked in the H2 security pass). Any real secret belongs in `dotnet user-secrets` or environment variables — never in a committed json file.

| Setting | Dev source | Prod source |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `appsettings.Development.json` (LOCAL-only, matches docker-compose.yml) | `ConnectionStrings__DefaultConnection` env var |
| `Jwt:Key` | `appsettings.Development.json` (DEV-ONLY placeholder; startup guard refuses in non-Dev env) | `Jwt__Key` env var — must be ≥64 random bytes, base64 |
| `Admin:InitialPassword` | `dotnet user-secrets` only (not on disk) | `Admin__InitialPassword` env var |
| `Admin:Email`, `Admin:PhoneNumber` | `appsettings.Development.json` (non-secret) | Env vars or json |

**History caveat.** The repo's git history prior to the H2 pass contains an old `Admin:InitialPassword = "Admin123!"` blob. Anyone with a pre-fix clone can see it. If that password was ever used against a real deployment, rotate the admin account now. Rewriting history is not worth the disruption but can be done with `git filter-repo` if it becomes a concern.

### URLs
- Frontend: http://localhost:3000
- API: http://localhost:5000
- Swagger: http://localhost:5000/swagger
- Admin panel: http://localhost:3000/admin

### Run Tests
```bash
dotnet test tests/CraftNow.API.Tests
```

---

## Key Entities

| Entity | Description |
|--------|-------------|
| ApplicationUser | Extends IdentityUser<Guid>. Has Role (Customer/Craftsman), Trades, Bio, IsVerified, IsBanned, PortfolioUrls, AvailabilityScheduleJson |
| Booking | Direct booking: Customer → Craftsman. Status workflow: Pending → Accepted/Rejected → Completed/Cancelled |
| JobRequest | Customer posts a job, craftsmen bid. Status: Open → InProgress → Completed/Cancelled. Has SubCategory, Address, ImageUrls, PreferredDate |
| Bid | Craftsman's offer on a JobRequest. Has Price, Message, ProposedDate |
| Review | 1-5 rating with optional comment. Links to either Booking or JobRequest |
| Favorite | Customer bookmarks a craftsman |
| Conversation | Chat between two users (User1Id, User2Id) |
| Message | Chat message within a Conversation |

## Enums
- **TradeType:** Plumber=1, Electrician=2, Carpenter=3, DrainCleaning=4, Handyman=5, HVAC=6, Finisher=7
- **BookingStatus:** Pending=1, Accepted=2, Rejected=3, Completed=4, Cancelled=5
- **JobRequestStatus:** Open=1, InProgress=2, Completed=3, Cancelled=4
- **BidStatus:** Pending=1, Accepted=2, Rejected=3
- **UserRole:** Customer=1, Craftsman=2 (Admin=3 on frontend only; backend uses Identity roles)
- **UrgencyLevel:** Flexible=1, Within3Days=2, Urgent=3
- **VerificationStatus:** None=0, Pending=1, Approved=2, Denied=3

---

## Roles & Access

| Role | Description | Access |
|------|-------------|--------|
| Customer | Books craftsmen, posts job requests | Browse, book, post jobs, review, chat |
| Craftsman | Accepts bookings, bids on jobs | Dashboard with stats, portfolio, verification |
| Admin | Platform management | /admin/* — full CRUD on users, bookings, jobs, reviews. Verify/ban users. One-way messaging to users. |

**Admin login:** Seeded on first startup. Credentials in appsettings.json (do NOT hardcode in CLAUDE.md). Check Program.cs for seed logic.

**Admin messaging is one-way:** Admin can message users (verification decisions, warnings). Users cannot message admin — they use /contact form instead.

---

## Authentication & Session Lifecycle

Short-lived access tokens + long-lived rotating refresh tokens. Users never see a re-login prompt as long as they open the app at least once every 30 days.

| Token | Lifetime | Where |
|---|---|---|
| Access (JWT) | **60 minutes** (dev) / 60-180 min recommended prod | `localStorage["token"]`, sent as `Authorization: Bearer …` and in SignalR `?access_token=…` |
| Refresh | **30 days** | `localStorage["refreshToken"]`, opaque string hashed + stored in `RefreshTokens` table. One-time use (rotated on every `/auth/refresh`). |

### Silent refresh flow (frontend)

- `src/web/src/lib/api.ts` exports:
  - `attemptRefresh()` — singleton-promise wrapper over `POST /auth/refresh`. Concurrent 401s all await the same refresh, then retry. On refresh failure, clears storage and dispatches `AUTH_EXPIRED_EVENT` on `window`.
  - `getValidAccessToken()` — reads the stored token, decodes `exp`, and proactively refreshes if dead or <30s from expiry. Used wherever the 401-retry interceptor can't (notably SignalR).
- `apiFetch` auto-retries any non-`/auth/` request once on 401 after calling `attemptRefresh`.
- `auth-context.tsx`:
  - On mount with an expired access token **but a valid refresh token**, exchanges the refresh before deciding the user is logged out. (The common case after lunch.)
  - Listens for `AUTH_EXPIRED_EVENT` and redirects to `/auth/login?redirect=<current>` when the session is truly dead.
- `chat-context.tsx` passes `accessTokenFactory: getValidAccessToken` to SignalR so reconnects after a long idle don't 401.

### Security posture (why short + rotating)

- Leaked access token → attacker has ≤60 min, not 7 days.
- Leaked refresh token → still single-use; next legitimate refresh revokes the attacker's copy automatically.
- Password change → `RevokeAllForUserAsync` kills every outstanding refresh token (see `AuthService.ChangePasswordAsync`). Access tokens still live up to 60 min but can't renew.
- Ban → `BanEnforcementMiddleware` checks `IsBanned` on every request + revokes refresh tokens immediately (see `AdminController.UpdateUser`). Access tokens valid for ≤60 min; no stale access past that.

### Endpoints

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/auth/login` | Returns `accessToken` + `refreshToken` |
| POST | `/api/v1/auth/register` | Same as login |
| POST | `/api/v1/auth/refresh` | Body: `{ refreshToken }`. Returns new pair. Rate-limited under `"auth"` policy. |
| POST | `/api/v1/auth/logout` | Body: `{ refreshToken }`. Revokes the refresh token server-side. Frontend fires this on logout (fire-and-forget). |

### When changing the auth contract

If you touch JWT claims, `Jwt:Key`, access-token lifetime, or the refresh endpoint, also:
1. Bump every existing user's sessions by revoking all refresh tokens (they'll silently log in next time if they have a password manager).
2. Update `decodeToken` in `auth-context.tsx` if claim names changed.
3. Update this section so the next maintainer isn't guessing.

---

## Core User Flows

### Flow A: Guided Service Request (Primary)
1. Homepage → Click trade → `/services/[trade]` (subcategory selection)
2. Click subcategory → Inline form appears (description, photos, address, phone, date)
3. Submit → Creates JobRequest with SubCategory → Goes to open work
4. Craftsmen see it in /jobs → Place bids with price + proposed date
5. Customer accepts a bid → Status: InProgress
6. Customer marks as done → Status: Completed → Can leave review

### Flow B: Direct Booking
1. Browse /craftsmen → Click craftsman profile
2. Click "Book" → Modal form (trade, description, photos, address, phone, date)
3. Craftsman sees in dashboard → Accept/Reject
4. Complete → Review

### Verification Flow
1. Craftsman uploads document in /settings → Status: Pending
2. Admin sees in /admin/verifications → Approve or Deny with reason
3. Decision sends real-time in-app message to craftsman via SignalR
4. Approved: verified badge appears. Denied: reason shown in settings + message.

---

## Coding Conventions

### Backend (.NET)
- Controllers in `Controllers/V1/` — route pattern: `/api/v1/[controller]`
- Services implement interfaces (IAuthService → AuthService)
- All services registered as Scoped in Program.cs
- DTOs in `Models/DTOs/{Feature}/` — separate Create/Update/Response DTOs
- Entity changes require EF migration: `dotnet ef migrations add [Name] && dotnet ef database update`
- DateTime: `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)` is set — handles UTC/Unspecified
- File uploads: POST /api/v1/files/upload — saves to wwwroot/uploads/{type}/ — returns full URL
- **After ANY backend change (service signature, DTO field, entity, controller endpoint, enum value, validation rule) you MUST update `tests/CraftNow.API.Tests/` in the same change.** Add new tests for new behavior; fix existing tests whose setup/assertions are now wrong. Do not leave the test project broken "to fix later" — a red test suite is treated as a failing build.

### Frontend (Next.js)
- App Router — pages in `src/app/`
- `'use client'` on any component with hooks, state, or event handlers
- API calls: use `api.{namespace}.{method}()` from `lib/api.ts` — never raw fetch
- Auth: `useAuth()` hook — provides user, token, login, register, logout, isAdmin
- i18n: `useLanguage()` hook — `t('key.path')` for all UI text. NEVER hardcode Georgian strings in JSX.
- Images: always use `imageUrl(url)` from utils — prepends API host for relative paths
- Dates: always use `formatDate(iso)` or `timeAgo(iso, locale)` — handles UTC normalization
- Design system: warm light theme (cream `#FFFDF7` + stone palette + amber `#f59e0b` accents) with a dark-mode toggle (stone-950 / stone-800 / amber on dark). Managed via `ThemeProvider` in `lib/theme-context.tsx` + Tailwind `dark:` variant classes. NO glassmorphism — that design was removed. Icons are Lucide (`lucide-react`), NOT emoji.
- All text must be bilingual — add keys to `lib/i18n/translations.ts` in BOTH `ka` and `en` sections.
- New pages for craftsmen browsing, jobs, etc. need `Suspense` wrapper if using `useSearchParams()`

### Translations Pattern
```typescript
// In translations.ts (BOTH ka and en sections):
sectionName: {
  keyName: 'Georgian text here',  // ka
  keyName: 'English text here',   // en
}

// In components:
const { t } = useLanguage();
<span>{t('sectionName.keyName')}</span>
```

### Subcategories
- Defined in `lib/subcategories.ts` as static constants — NOT in the database
- Each has: id (slug), nameKey (translation key), icon (emoji), gradient, priceRange
- Price ranges are market-researched for Tbilisi (GEL)
- To add a new subcategory: add to SUBCATEGORIES + add translations + add price

### Adding New Trades
No DB migration needed — trades are enum values stored in the comma-joined `Trades` column. Checklist of every place to update (missing any breaks type-exhaustiveness):

1. **Backend enum:** `src/CraftNow.API/Models/Enums/TradeType.cs`
2. **Frontend enum mirror:** `src/web/src/lib/types.ts` — must match backend exactly
3. **`src/web/src/lib/constants.ts`:** add entry to ALL of these records — `TRADE_LABELS`, `TRADE_ICON_NAMES`, `TRADE_ICON_COLORS`, `TRADE_BANNER_COLORS`, `TRADE_ICONS` (emoji fallback), `TRADE_KEYS`, and append to `ALL_TRADES`
4. **`src/web/src/lib/subcategories.ts`:** add `SUBCATEGORIES[TradeType.X]` entry + `TRADE_SLUGS`, `TRADE_TO_SLUG`, `TRADE_HERO_GRADIENTS`
5. **`src/web/src/components/ui/TradeIcon.tsx`:** import Lucide icon and add to `TRADE_LUCIDE_ICONS`
6. **`src/web/src/lib/i18n/translations.ts`:** add entries in BOTH `ka` and `en` blocks across `trades`, `tradeDescriptions`, `subDescriptions`, and `subcategories` objects
7. **`src/web/src/app/admin/jobs/page.tsx`:** has a hardcoded `TRADES` array (does NOT use `ALL_TRADES`) — append there too

---

## Design System (Editorial Redesign)

CraftNow is currently in the middle of an **Aesop × Cereal × The Row** editorial redesign. Warm paper backgrounds, giant Instrument Serif headlines with italic terracotta emphasis, hairline borders instead of shadows, mono-type kickers, ornament dividers. No emoji, no generic SaaS vocabulary, no glassmorphism. Reference HTML + JSX source of truth lives at the repo root: `CraftNow Redesign.html` + `cn/*.jsx` (prototypes only — do not import from them at runtime).

### Tokens

All tokens are CSS custom properties in `src/web/src/app/globals.css` (Tailwind v4 `@theme` — **no `tailwind.config.ts`**). Container is capped at **1320px** (not 1360).

| Variable | Purpose |
|---|---|
| `--ink`, `--ink-soft` | Primary text / dark surfaces |
| `--paper`, `--paper-warm`, `--paper-deep` | Warm background layers |
| `--line`, `--line-soft`, `--line-paper` | Hairline borders (1.5px max) |
| `--muted`, `--muted-dark` | Secondary text |
| `--accent`, `--accent-ink`, `--accent-soft` | Terracotta emphasis (OKLCH) |
| `--verified` | Verified checkmark blue (separate from accent) |

Dark mode inverts paper ↔ ink via `html.dark` + `@custom-variant dark`. Legacy `bg-stone-*` / `bg-amber-*` Tailwind classes remain available so unmigrated pages keep rendering.

### Fonts

Loaded in `src/web/src/app/layout.tsx` via `next/font/google`:

- **Instrument Serif** (regular + italic) → `--font-serif` — headlines, italic accent words
- **Inter Tight** (400/500/600) → `--font-sans` — body default
- **JetBrains Mono** (400/500) → `--font-mono` — kickers, stats labels, data
- **Noto Sans Georgian** + **Noto Serif Georgian** — Georgian fallback. On `body.lang-ka` the `.serif` class swaps to Noto Serif Georgian because Instrument Serif is Latin-only.

### Primitives (`src/web/src/components/editorial/*`)

New editorial components. Reach for these first on any redesigned page.
(This folder was briefly named `cn/` during development to mirror the reference
prototype's `window.CN_*` namespace; renamed to `editorial/` since the two-letter
name was meaningless to anyone who hadn't seen the prototype and collided with
the root-level `/cn/` reference folder in `.gitignore`.)

| File | Purpose |
|---|---|
| `Kicker.tsx` | Uppercase mono label, 11px, 0.12em tracking, 55% opacity |
| `SectionHead.tsx` | Kicker + giant serif title with italic accent + optional right slot |
| `Reveal.tsx` | IntersectionObserver fade-up-on-scroll wrapper with `delay` prop |
| `Photo.tsx` | `<img>` with tint fallback + striped `IMG · label` placeholder for dev |
| `Stars.tsx` | 5 SVG stars, accent filled / current faded |
| `Ornament.tsx` | 80×16 SVG ring-divider (two hairlines + ringed dot) |
| `LiveTicker.tsx` | Rotating 3.2s one-liner with pulsing green dot |
| `SearchInput.tsx` | Pill hairline search with submit arrow |
| `Chip.tsx` | Filter pill, `active` state inverts to ink bg |
| `CraftsmanCardCn.tsx` | Portrait craftsman card (4:5 photo, verified/available badges) |
| `ProRow.tsx` | List-view craftsman row, hairline-bordered, columns collapse when data absent |

### Restyled shared UI primitives

`src/web/src/components/ui/` — variants and colors changed, APIs preserved:

- `Button.tsx` — `.btn-primary` (ink → accent on hover), `.btn-secondary` (hairline inverts), `.btn-ghost` (transparent). Legacy `variant="accent"` / `variant="danger"` alias onto `primary`/`secondary`.
- `GlassCard.tsx` — frosted-glass stripped; now a hairline paper panel. API kept for back-compat.
- `Input.tsx`, `Modal.tsx`, `StatusBadge.tsx` — hairline borders, transparent / paper backgrounds, mono labels.

### Redesigned pages

| Route | State |
|---|---|
| `/` | **Editorial** (Phase 7): hero + live ticker + stats marquee + category tiles + dark "how it works" + featured row + editorial split + terracotta CTA |
| `/services` | **Editorial** (Phase 4): hero + index table + bento + pricing panels + drawer |
| `/craftsmen` | **Editorial** (Phase 5): hero + filter chips + Grid/List/Map views |
| `/craftsmen/[id]` | **Editorial** (Phase 6): breadcrumb + hero + sticky tabs (About / Past work / Reviews / Availability) |
| Nav + Footer | **Editorial** (Phase 3): new `FooterCn.tsx` replaces legacy `Footer.tsx` via `layout.tsx` |

### Not yet redesigned (legacy amber/stone look cascades through restyled primitives)

`/dashboard`, `/settings`, `/jobs`, `/jobs/new`, `/messages`, `/favorites`, `/auth/*`, `/admin/**`, `/services/[trade]`, `/about`, `/faq`, `/contact`, `/terms`, `/privacy`. Visual drift on these pages (buttons/cards/inputs pick up new editorial styling) is **expected and accepted** — do not regress them to the old look. If a specific cascade breaks a page fatally, patch that page rather than re-broadening the primitive.

### i18n conventions for redesign copy

New editorial copy lives under `cn.*` in `src/web/src/lib/i18n/dicts/{en,ka}.ts`:

- `cn.home.*` — homepage headlines, kickers, section titles, CTA copy
- `cn.ticker.*` — rotating live-ticker messages (static brand voice, not real events)
- `cn.stats.*` — marquee stat labels (static marketing numbers)

Extensions of existing page namespaces (e.g. the Phase 6 additions to `craftsmanProfile.*`) stay co-located with their peer keys. **Russian gets no new keys** — ru falls through to en via the existing resolver in `language-context.tsx`. Do not add editorial copy to `dicts/ru.ts`.

### Rules when editing

- Headlines use `.serif` class + `clamp(...)` sizing + `letterSpacing: '-0.02em'` or tighter. Last word in italic + `color: 'var(--accent)'` for editorial accents.
- Borders are `1px solid var(--line-soft)` or `1.5px solid var(--ink)` — no box shadows on cards.
- Never hardcode Georgian/Russian strings. Add to the dicts.
- Placeholder imagery uses curated Unsplash URLs keyed off `TradeType` (see `TRADE_VISUAL` in `src/web/src/app/services/page.tsx` and `src/web/src/app/page.tsx`). If perf becomes an issue, cache to `/public/cn-stock/` and swap.
- The reference `CraftNow Redesign.html` + `cn/*.jsx` files are **prototypes** — they load `cn.*.jsx` via script tags and use `window.CN_DATA`. They are not built or imported. When they disagree with the actual implementation, the implementation wins (they haven't been kept in sync after Phase 1).

---

## Testing

- xUnit + FluentAssertions + Moq + EF InMemory
- InMemory EF Core for service tests, Moq for controller tests
- Test helpers: `TestDbContextFactory.Create()`, `TestDataSeeder.*`, `ControllerTestHelper.SetUserClaims()`
- Pattern: `MethodName_Scenario_ExpectedResult`
- **Test-update rule (see also Coding Conventions → Backend):** every backend change must be accompanied by matching test updates in the same change. This includes: new service methods → add tests; changed signatures/fields → fix existing tests; new DTO validation → add boundary tests; new controller endpoint → add at least happy-path + auth-failure tests. Run `dotnet test tests/CraftNow.API.Tests` before considering a backend task complete.

---

## Git Workflow

- **Main branch:** `main` (production-ready)
- **Development:** Create feature branches, merge via PR to main
- **DO NOT** create git worktrees — work directly on branches
- **DO NOT** amend published commits
- Commit messages: concise, descriptive (e.g., "add craftsman portfolio gallery")
- All documentation and comments in English

---

## Known Issues & Technical Debt

### Bugs
- White dropdown styling on some admin pages — native `<select>` options don't fully respect dark theme in all browsers
- `AgentDebugLog` code in AuthService.cs and AuthController.cs — leftover debug logging from a previous session, should be removed
- `debug-458be9.log` in project root — delete this file

### Missing Features (Planned)
- Email notifications (Brevo/SMTP integration)
- Payment processing (BOG iPay / TBC Pay)
- Mobile app (React Native wrapper)
- Repeat booking ("Book again" button)
- Invoice/receipt PDF generation
- Craftsman badges (Top Rated, Fast Responder)

### Technical Debt
- N+1 query in CraftsmanService.GetCraftsmenAsync — loops through craftsmen, queries reviews per craftsman
- No pagination on some admin endpoints
- No rate limiting on API
- No soft deletes — hard deletes only
- JWT doesn't include craftsman-specific claims (trades, verified status)
- The `Trades` value converter (List<TradeType> → comma string) doesn't support `Contains()` in LINQ-to-SQL — filtering happens client-side after fetch
- Test coverage gap: ChatHub not unit tested (requires integration test setup)
- SignalR connection tracking uses static Dictionary — works for single server only

### Security Notes
- Admin credentials are seeded in Program.cs — change password after first login
- File uploads limited to 5MB, allowed types: jpg/jpeg/png/webp/pdf
- CORS restricted to localhost:3000 — update for production
- Banned users are blocked at login. Existing access tokens stay valid up to 60 min; their refresh tokens are revoked immediately so they can't renew. `BanEnforcementMiddleware` additionally rejects every authenticated request from a banned user within a few seconds (memory cache TTL).

---

## Craftsman Discovery Map

`/craftsmen?view=map` shows a Leaflet + OpenStreetMap view of craftsmen with opt-in visibility. Two pin types + a privacy layer:

### Data model (on `ApplicationUser`)

| Field | Purpose |
|---|---|
| `MapPresenceMode` (enum) | `Off` (default) / `Static` / `Live` — craftsman's choice, set in `/settings` |
| `ServiceLatitude/Longitude` | Home base. Pin source for Static mode. Also used by job-distance badges on `/jobs` (Option C feature) |
| `CurrentLatitude/Longitude` | Live GPS coord from the browser — only used when in Live mode |
| `OnlineUntil` (UTC) | TTL for Live-mode visibility. Each heartbeat bumps this by 15 min |

### Client contract

| Caller | Calls | Lifecycle |
|---|---|---|
| Customer on `/craftsmen?view=map` | `GET /api/v1/craftsmen/map` | Anonymous; just renders pins |
| Craftsman toggling "Go online" | `POST /craftsmen/me/presence` with `{ lat, lng }` | Every 5 min while tab is open (via `PresenceProvider`) |
| Craftsman toggling off / closing tab | `POST /craftsmen/me/presence/offline` | Also fired on `beforeunload` via `fetch(..., { keepalive: true })` |

### Privacy: the 250m jitter

All coords returned by `GET /craftsmen/map` pass through `Infrastructure/Geocoding/MapCoordJitter.Round`, which snaps to a 0.00225° grid (~250m at Tbilisi's latitude). Deterministic — same input always produces the same output so pins don't "jump" between requests. The raw coord stays server-side. If the DB is compromised, the raw coord is exposed; this is acceptable given the feature's scope (anyone can already find a craftsman by seeing the jittered pin).

### Known limitations

1. **iOS Safari backgrounded tab throttles heartbeats to near-zero.** A craftsman who backgrounds the tab drops off the map within 15 min (TTL) even if they intended to stay online. Only fix is a native mobile app with background-location permission. Document this for craftsmen.
2. **Desktop laptop geolocation accuracy is 1–5 km** (Wi-Fi database, not GPS). The 250m jitter blunts this somewhat; still expect some pins to land in the wrong neighborhood on laptop-only users.
3. **`beforeunload` offline beacon is best-effort.** Browsers occasionally kill the request mid-flight. 15-min TTL is the backstop — craftsmen will drop off by then regardless.
4. **No scheduled cleanup job** removes expired `OnlineUntil` rows. Not strictly needed (the map query filters them out) but nightly batch update of `OnlineUntil = NULL WHERE OnlineUntil < NOW() - 30min` would keep the table tidy and make analytics simpler.

### Files

- `src/CraftNow.API/Infrastructure/Geocoding/MapCoordJitter.cs` — the grid-snap helper
- `src/CraftNow.API/Services/CraftsmanService.cs` — `GetMapPinsAsync`, `UpdatePresenceAsync`, `GoOfflineAsync`
- `src/CraftNow.API/Controllers/V1/CraftsmenController.cs` — the three map/presence endpoints
- `src/web/src/components/craftsmen/CraftsmenMap.tsx` — Leaflet component, fetches pins, renders static vs live icons, handles "Use my location"
- `src/web/src/lib/presence-context.tsx` — heartbeat loop + beforeunload beacon
- `src/web/src/components/layout/PresenceToggle.tsx` — nav-level online/offline toggle
- `src/web/src/components/settings/ServiceLocationSection.tsx` — 3-way mode radio + workshop address input

---

## Quick Reference — Key Commands

```bash
# Build backend
dotnet build src/CraftNow.API

# Build frontend
cd src/web && npm run build

# Run all tests
dotnet test tests/CraftNow.API.Tests

# Create migration
cd src/CraftNow.API && dotnet ef migrations add [MigrationName]

# Apply migration
cd src/CraftNow.API && dotnet ef database update

# Start PostgreSQL
docker compose up -d

# Stop PostgreSQL (keeps data)
docker compose down

# Stop PostgreSQL (DELETES ALL DATA)
docker compose down -v

# Start API
dotnet run --project src/CraftNow.API

# Start frontend
cd src/web && npm run dev
```

---

## API Endpoint Summary

### Auth
- `POST /api/v1/auth/register` — Register; returns `{ accessToken, refreshToken }`
- `POST /api/v1/auth/login` — Login (checks IsBanned); returns `{ accessToken, refreshToken }`
- `POST /api/v1/auth/refresh` — Body `{ refreshToken }` → new pair. Rotates on use. Frontend auto-calls this on 401.
- `POST /api/v1/auth/logout` — Body `{ refreshToken }` → revokes server-side
- `POST /api/v1/auth/forgot-password` — Body `{ email }` → always 200 (prevents email enumeration)
- `POST /api/v1/auth/reset-password` — Body `{ email, token, newPassword }`; revokes all refresh tokens for the user
- `PATCH /api/v1/auth/profile` [Auth] — Update profile (inc. `serviceLocationQuery` for craftsmen)
- `POST /api/v1/auth/change-password` [Auth] — Change password; revokes all refresh tokens

### Craftsmen
- `GET /api/v1/craftsmen?trade=&search=&page=&pageSize=` — Browse (paginated)
- `GET /api/v1/craftsmen/{id}` — Profile detail (includes `mapPresenceMode` for the viewing craftsman's own UI)
- `GET /api/v1/craftsmen/map?trade=&verifiedOnly=&availableOnly=` — Public discovery-map pins. Only returns craftsmen who've opted in (Static with coord, or Live with unexpired TTL). Coordinates are server-side jittered to ~250m via `MapCoordJitter`.
- `POST /api/v1/craftsmen/me/presence` [Auth] — Live-presence heartbeat. Body `{ latitude, longitude }`. Sets `CurrentLat/Lng` and bumps `OnlineUntil` by 15 min. Returns 403 if the caller isn't in Live mode. Rate-limited under `"messaging"` (30/min/user).
- `POST /api/v1/craftsmen/me/presence/offline` [Auth] — Explicit toggle-off; clears `OnlineUntil`. Also fired via `fetch(..., { keepalive: true })` on tab close.

### Bookings
- `POST /api/v1/bookings` [Auth] — Create booking
- `GET /api/v1/bookings/my` [Auth] — My bookings
- `GET /api/v1/bookings/{id}` [Auth] — Booking detail
- `PATCH /api/v1/bookings/{id}/status` [Auth] — Update status

### Job Requests
- `GET /api/v1/jobrequests?trade=&search=&page=&pageSize=` — Browse open jobs (paginated)
- `GET /api/v1/jobrequests/{id}` — Job detail
- `GET /api/v1/jobrequests/my` [Auth] — My jobs (all statuses)
- `POST /api/v1/jobrequests` [Auth] — Post job
- `POST /api/v1/jobrequests/{id}/bids` [Auth] — Place bid
- `POST /api/v1/jobrequests/{jobId}/bids/{bidId}/accept` [Auth] — Accept bid
- `POST /api/v1/jobrequests/{id}/complete` [Auth] — Mark done
- `DELETE /api/v1/jobrequests/{id}` [Auth] — Delete (Open only)

### Reviews
- `GET /api/v1/craftsmen/{id}/reviews` — List reviews for craftsman
- `POST /api/v1/craftsmen/{id}/reviews` [Auth] — Leave review

### Favorites
- `POST /api/v1/favorites/{craftsmanId}` [Auth] — Toggle
- `GET /api/v1/favorites` [Auth] — List

### Messages
- `GET /api/v1/messages/conversations` [Auth] — List conversations
- `GET /api/v1/messages/conversations/{userId}` [Auth] — Get/create conversation
- `POST /api/v1/messages/send` [Auth] — Send (blocked to admin accounts for non-admins)
- `GET /api/v1/messages/unread-count` [Auth] — Unread badge count
- `POST /api/v1/messages/conversations/{id}/read` [Auth] — Mark read

### Files
- `POST /api/v1/files/upload?type=` [Auth] — Upload file (profiles/jobs/portfolio/verifications)

### Admin (all require Admin role)
- `GET /api/v1/admin/stats` — Dashboard statistics
- `GET /api/v1/admin/users?role=&search=&page=` — User list
- `GET /api/v1/admin/users/{id}` — User detail
- `PATCH /api/v1/admin/users/{id}` — Update user (ban/verify/role)
- `DELETE /api/v1/admin/users/{id}` — Delete user
- `POST /api/v1/admin/users/{id}/make-admin` — Promote to admin
- `GET /api/v1/admin/verifications` — Pending verifications
- `POST /api/v1/admin/users/{id}/verify-decision` — Approve/deny (sends SignalR message)
- `GET /api/v1/admin/bookings?status=` — All bookings
- `PATCH /api/v1/admin/bookings/{id}/status` — Force status change
- `GET /api/v1/admin/jobs?status=&trade=` — All jobs
- `DELETE /api/v1/admin/jobs/{id}` — Force delete
- `GET /api/v1/admin/reviews` — All reviews
- `DELETE /api/v1/admin/reviews/{id}` — Delete review

### SignalR Hub
- Endpoint: `/hubs/chat?access_token={jwt}`
- Events: `ReceiveMessage` (incoming message)
- Methods: `SendMessage(recipientId, content)`, `MarkAsRead(conversationId)`
