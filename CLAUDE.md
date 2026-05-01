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
│   │   ├── Infrastructure/         # Cross-cutting wiring
│   │   │   ├── Startup/            # AddCraftNow* extensions (auth, cors, rate limits, seed, security headers)
│   │   │   ├── Validation/         # Custom DataAnnotations (SafeUrl, MaxCount)
│   │   │   ├── Security/           # Ban enforcement middleware etc.
│   │   │   ├── Geocoding/          # MapCoordJitter (~250m privacy snap)
│   │   │   ├── Email/, Payments/, Storage/, Seeding/, ErrorHandling/
│   │   │   └── StateMachines.cs    # Booking / JobRequest / Bid transition guards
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
│           │   ├── layout/         # Navbar, FooterCn (active), Footer (legacy), MobileMenu, NotificationBell, PresenceToggle
│           │   ├── ui/             # Button, Input, GlassCard, Modal, etc. (restyled to hairline editorial look)
│           │   ├── editorial/      # Redesigned primitives — Kicker, SectionHead, Photo, Stars, Ornament, SearchInput, Chip, CraftsmanCard, ProRow, LiveTicker, Reveal
│           │   ├── craftsmen/      # CraftsmanCard (legacy, still used by /favorites), TradeFilter, BookingForm
│           │   ├── jobs/           # JobRequestCard, BidCard, BidForm
│           │   ├── dashboard/      # BookingRow, JobRequestRow, StatsOverview
│           │   └── services/       # ServiceRequestForm
│           └── lib/
│               ├── api.ts          # Centralized API client + AUTH_EXPIRED_EVENT / AUTH_LOGOUT_EVENT
│               ├── types.ts        # TypeScript interfaces + enums
│               ├── constants.ts    # Trade labels, status colors, etc.
│               ├── subcategories.ts # Static subcategory catalog (per-trade, with Tbilisi GEL price ranges)
│               ├── utils.ts        # formatGEL, timeAgo, imageUrl, getInitials, isSafeRedirect, etc.
│               ├── trade-search.ts # Keyword → TradeType resolver for hero search
│               ├── theme-context.tsx     # Light/dark theme provider
│               ├── auth-context.tsx      # JWT auth context
│               ├── chat-context.tsx      # SignalR messaging + notification context
│               ├── presence-context.tsx  # Craftsman heartbeat / beforeunload beacon
│               ├── craftsman-presence-cache.ts  # LocalStorage cache for own presence mode
│               └── i18n/                 # Trilingual dicts (ka primary, en secondary, ru falls through to en)
├── tests/
│   └── CraftNow.API.Tests/        # 307 unit tests (xUnit + FluentAssertions + Moq + EF InMemory)
├── cn/                             # Legacy redesign prototypes — do NOT import at runtime
├── docs/                           # Long-form design notes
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

**Admin login:** Seeded on first startup by `Infrastructure/Startup/SeedCraftNow.cs`. Email + phone come from `appsettings.Development.json` (non-secret); the initial password comes from `dotnet user-secrets` (see the **Secrets & local dev setup** section above — H2 moved it off disk). If the secret is missing the seeder logs a clear error and exits rather than falling back to a hardcoded default.

**Admin messaging is one-way:** Admin can message users (verification decisions, warnings, announcements). Platform-generated admin notifications carry `Message.IsSystem = true` so the chat UI renders them with distinct styling and suppresses the reply composer (M11). Regular users cannot initiate a chat with an admin — they use /contact form instead.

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

- Leaked access token → attacker has ≤60 min, not 7 days. Password change additionally rotates Identity's `SecurityStamp`, which is embedded in the JWT as the `ssv` claim and checked on every request by `AddCraftNowAuth`'s `OnTokenValidated` hook — so the attacker's token dies on the **next request** after the owner resets their password, not up to 60 min later (M15).
- Leaked refresh token → still single-use; next legitimate refresh revokes the attacker's copy automatically.
- Password change → `RevokeAllForUserAsync` kills every outstanding refresh token (see `AuthService.ChangePasswordAsync`) AND bumps `SecurityStamp` via Identity, invalidating every outstanding access token on next use.
- Password reset → same as password change: all refresh tokens revoked, `SecurityStamp` rotated.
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
3. Keep the `ssv` claim populated from `user.SecurityStamp` — dropping it will either lock everyone out (if the `OnTokenValidated` hook still runs) or silently remove the post-reset exposure-window protection (if the hook is also removed). Removing both is a security regression.
4. Update this section so the next maintainer isn't guessing.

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
- API calls: use `api.{namespace}.{method}()` from `lib/api.ts` — never raw fetch. Errors throw `ApiError` with `.message` (user-safe canned/curated text — fine to show in toasts), `.detail` (raw server text — log only, never render), `.status` (HTTP code), and `.isCanned` (true when `.message` is a generic status-class fallback that should be localized via `useErrorMessage`; false when the server returned a specific message we passed through). 5xx responses always get a canned message; backend ProblemDetails titles are filtered out so users never see "An error occurred while processing your request."
- Localized errors: `useErrorMessage()` (from `@/lib/i18n`) returns a translator function — `const errMsg = useErrorMessage(); ... catch (err) { setError(errMsg(err)); }` — that returns a localized string for canned errors and passes through server-curated `ApiError.message` unchanged. Use this everywhere user-facing instead of `err.message` directly.
- Rate-limit recovery: on 429 with a short `Retry-After`, `apiFetch` automatically waits + retries once (capped at 5s) so brief throttling is invisible. Long waits surface as `ApiError(429)` for the UI. Background polling in `chat-context.tsx` enters a 60s cooldown after any 429 from a refresh, then resumes on its own.
- Error boundaries: `app/error.tsx` catches render-time errors below the root layout; `app/global-error.tsx` is the last-resort boundary if the layout itself throws. Unhandled promise rejections + window errors flow through `components/layout/GlobalErrorListeners.tsx` which logs to `console.warn` (and is the hook for any future Sentry-style telemetry).
- Auth: `useAuth()` hook — provides user, token, login, register, logout, isAdmin
- i18n: `useLanguage()` hook — `t('key.path')` for all UI text. NEVER hardcode Georgian / Russian strings in JSX. If a key is missing `t()` returns the key itself as a fallback, so don't rely on `t('x') !== 'x'` checks — add the key to all dicts instead.
- Images: always use `imageUrl(url)` from utils — prepends API host for relative paths and refuses non-http(s) schemes (H9).
- Redirects: use `isSafeRedirect()` from utils before calling `router.push()` on any query-param-derived URL (H8 open-redirect guard).
- Dates: always use `formatDate(iso)` or `timeAgo(iso, locale)` — handles UTC normalization. For DTOs that cross the wire use `DateTimeOffset` not `DateTime` (M13 timezone fix).
- Design system: warm light theme (cream `#FFFDF7` + stone palette + amber `#f59e0b` accents) with a dark-mode toggle (stone-950 / stone-800 / amber on dark). Managed via `ThemeProvider` in `lib/theme-context.tsx` + Tailwind `dark:` variant classes. NO glassmorphism — that design was removed. Icons are Lucide (`lucide-react`), NOT emoji.
- All text must be at minimum ka + en — add keys to **both** `lib/i18n/dicts/ka.ts` and `lib/i18n/dicts/en.ts`. Russian (`dicts/ru.ts`) is optional; missing ru keys fall through to en via the resolver in `language-context.tsx`. New editorial-redesign copy lives under the `cn.*` namespace.
- New pages for craftsmen browsing, jobs, etc. need `Suspense` wrapper if using `useSearchParams()`
- Logout: the `logout()` function in `auth-context.tsx` dispatches an `AUTH_LOGOUT_EVENT` on window. Per-session caches (chat unread counts, notification list, presence heartbeat) listen for it and wipe themselves so user B logging in on the same device doesn't inherit user A's state (M19).

### Translations Pattern

Dicts live in `src/web/src/lib/i18n/dicts/{ka,en,ru}.ts` — one file per locale, same shape. `translations.ts` just re-exports them. Adding a key means editing **both** `ka.ts` and `en.ts` (ru is optional — falls through to en).

```typescript
// In src/web/src/lib/i18n/dicts/ka.ts:
sectionName: {
  keyName: 'ქართული ტექსტი აქ',
}

// In src/web/src/lib/i18n/dicts/en.ts:
sectionName: {
  keyName: 'English text here',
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
No DB migration needed — trades are stored as native Postgres `int[]` on `AspNetUsers.TradeIds` with a GIN index, and EF Core translates `.Contains()` to `= ANY(...)` so filtering is server-side. Checklist of every place to update (missing any breaks type-exhaustiveness):

1. **Backend enum:** `src/CraftNow.API/Models/Enums/TradeType.cs`
2. **Frontend enum mirror:** `src/web/src/lib/types.ts` — must match backend exactly
3. **`src/web/src/lib/constants.ts`:** add entry to ALL of these records — `TRADE_LABELS`, `TRADE_ICON_NAMES`, `TRADE_ICON_COLORS`, `TRADE_BANNER_COLORS`, `TRADE_ICONS` (emoji fallback), `TRADE_KEYS`, and append to `ALL_TRADES`
4. **`src/web/src/lib/subcategories.ts`:** add `SUBCATEGORIES[TradeType.X]` entry + `TRADE_SLUGS`, `TRADE_TO_SLUG`, `TRADE_HERO_GRADIENTS`
5. **`src/web/src/lib/trade-search.ts`:** add keyword aliases so the hero search resolves plain-language queries to the new trade
6. **`src/web/src/components/ui/TradeIcon.tsx`:** import Lucide icon and add to `TRADE_LUCIDE_ICONS`
7. **`src/web/src/lib/i18n/dicts/ka.ts` + `dicts/en.ts`:** add entries across `trades`, `tradeDescriptions`, `subDescriptions`, and `subcategories` objects (ru optional)
8. **`src/web/src/app/admin/jobs/page.tsx`:** has a hardcoded `TRADES` array (does NOT use `ALL_TRADES`) — append there too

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
| `SearchInput.tsx` | Pill hairline search with submit arrow (100-char maxLength, M21) |
| `Chip.tsx` | Filter pill, `active` state inverts to ink bg |
| `CraftsmanCard.tsx` | Portrait craftsman card (4:5 photo, verified/available badges). Was `CraftsmanCardCn.tsx` — renamed in the L1 sweep. The legacy `components/craftsmen/CraftsmanCard.tsx` is a different component kept for /favorites (which needs heart-toggle UI) — import one or the other deliberately. |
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

- xUnit + FluentAssertions + Moq + EF InMemory. **Current count: 307 tests, all green.** Run: `dotnet test tests/CraftNow.API.Tests`.
- InMemory EF Core for service tests, Moq (`Mock<UserManager<ApplicationUser>>` etc.) for Identity-dependent paths, Moq for controllers that need claims.
- Test helpers:
  - `TestDbContextFactory.Create()` — fresh InMemory DbContext per test
  - `TestDataSeeder.*` — pre-built users / bookings / jobs / reviews
  - `ControllerTestHelper.SetUserClaims()` — stamps a HttpContext.User onto a controller
  - `Validation/DataAnnotationsRunner` — runs `[Validate]` attributes against a DTO so you can assert exact boundary behavior (used heavily by the M1 DTO-bounds tests)
- Pattern: `MethodName_Scenario_ExpectedResult`. Example: `RegisterAsync_JwtIncludesSecurityStampClaim`, `UpdateBookingStatusAsync_CompletedToCancelled_ReturnsInvalidOperation`.
- **InMemory limitation you will hit:** `ExecuteUpdateAsync`, raw SQL, and any `FromSqlRaw`/`ExecuteSqlRaw` require a relational provider and throw at test time. Services that want to use them need either (a) a code path that still works with SaveChanges for testing, or (b) a separate Testcontainers-Postgres integration test. See `CraftsmanService.UpdatePresenceAsync` for the documented trade-off (M6).
- **Test-update rule (see also Coding Conventions → Backend):** every backend change must be accompanied by matching test updates in the same change. This includes: new service methods → add tests; changed signatures/fields → fix existing tests; new DTO validation → add boundary tests; new controller endpoint → add at least happy-path + auth-failure tests; new state-machine transition in `StateMachines.cs` → add allowed + rejected cases. A red test suite is treated as a failing build.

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

### Bugs (outstanding)
- White dropdown styling on some admin pages — native `<select>` options don't fully respect dark theme in all browsers. Known cascade from the editorial redesign; the admin panel is explicitly out of scope for that redesign.

### Missing Features (Planned)
- Email notifications (Brevo/SMTP integration) — backend hooks exist; provider not wired
- Payment processing (BOG iPay / TBC Pay)
- Mobile app (React Native wrapper)
- Repeat booking ("Book again" button)
- Invoice/receipt PDF generation
- Craftsman badges (Top Rated, Fast Responder)

### Technical Debt
- `OnlineUntil` heartbeat race (M6): two rapid presence POSTs in the same ~100ms window can overwrite each other's coord update. Impact is minor (later write wins, TTL still extends). The proper fix is `ExecuteUpdateAsync` with a single `UPDATE` — but that API requires a relational provider, and our test suite uses EF InMemory. Options documented at the patched site in `CraftsmanService.UpdatePresenceAsync`. Cheap mitigation if it matters: add `[ConcurrencyCheck]` on `OnlineUntil`.
- No pagination on some admin endpoints (deferred with the admin-panel redesign).
- No soft deletes for most entities — hard delete only (except ApplicationUser, which has `IsDeleted`).
- JWT doesn't include craftsman-specific claims (trades, verified status). `ssv` (SecurityStamp) is included (M15); other claims still require a DB round-trip.
- Test coverage gap: ChatHub not unit tested (requires integration test setup with Testcontainers or similar).
- SignalR connection tracking uses a static `Dictionary<Guid, string>` — works for a single server only. Move to Redis-backed user-tracker when horizontal scaling becomes a real concern.
- No scheduled cleanup job for expired `OnlineUntil` rows (map query filters them out; nightly batch would just keep the table tidy).
- i18n: `t()` returns the key string as a fallback when a translation is missing. Means typos silently render the key path in the UI — add dicts for every key you `t()` against.

### Security Posture (post-audit)

The full-stack security audit ran across Waves 1–4 (9 HIGH, 22 MEDIUM, 12 LOW findings, all addressed except M6 above — see `docs/` or ask the owner for the inventory). A follow-up delta sweep caught 4 more (D1–D4), now also closed. Highlights of what's baked in:

**Authentication / session**
- Admin seed password comes from `dotnet user-secrets` (not disk). `appsettings.Development.json` is gitignored; startup guard (`Program.cs`) refuses any `Jwt:Key` starting with `DEV-` outside Development env (H2).
- ASP.NET Identity `RequireUniqueEmail = true`; `UpdateProfileAsync` rejects duplicate emails (H1).
- `SecurityStamp` embedded in JWT as `ssv` claim; `OnTokenValidated` hook rejects tokens issued before the latest password change / reset (M15).
- Login page routes every `?redirect=` through `isSafeRedirect()` (relative same-origin only, blocks `https://evil.com` and protocol-relative `//evil.com`) — H8.
- Rate-limit policies in `Infrastructure/Startup/AddCraftNowRateLimits.cs`: a **global limiter** of 200 req/min per authenticated user (or per IP for anonymous) covers every endpoint by default; SignalR hubs, Swagger, and `/uploads/*` are exempt. **Named policies** stack on top: `auth`, `register`, `upload`, `messaging`, `public-read` (M2–M4 + the global addition). Every 429 carries `Retry-After: <seconds>` (RFC 6585) and a `{ error, retryAfter }` JSON body via `OnRejected`; `apiFetch` honors short waits transparently. Rejections log at `Warning` level so dashboards surface them.

**Authorization / IDOR**
- Chat `MarkAsRead` enforces conversation membership — outsiders get 403 rather than silently flipping read-state or enumerating conversation IDs via side-effect timing (D1). Applies to both REST and SignalR paths.
- Payment, Quote, Referral, Availability, Favorite, Notification, Admin, Bookings, JobRequests services all scope writes to `CurrentUserId` or verify dual-party participation.

**Input validation**
- Every money DTO uses `[Range(0, 999_999)]`; every bio/message uses `[MaxLength]`; URL-array fields use `[MaxCount(N)]` + `[SafeUrl]` (M1). `SafeUrl` rejects non-http(s) schemes server-side, mirrored client-side by `imageUrl()` on every `<img src>` site (H9 + D3).
- Booking creation asserts `craftsmanId != customerId` and target role == Craftsman (H5).
- Reviews require a matching completed Booking or accepted JobRequest bid; unique `(reviewerId, bookingId)` prevents duplicates (H3).
- Bid acceptance is atomic: `JobRequest.RowVersion` + transaction + `StateMachines.CanTransition` guard; idempotent controller on the same bidId (H4 + M10).
- Pagination clamping: every paginated read endpoint (`CraftsmanService`, `AdminService`, `JobRequestService`, `NotificationService`) hard-caps `pageSize` — trivial memory-DoS via `?pageSize=99999999` is closed (D2).

**CORS / headers**
- CORS: explicit `WithMethods` + `WithHeaders` lists instead of `AllowAny*` (M20). Origins come from `Cors:AllowedOrigins` config. For production, set that env var to your real frontend origins — not `*`. **Adding a new SDK to the frontend may require enumerating its bespoke headers** in `AddCraftNowCors.cs` — e.g. `@microsoft/signalr` requires `X-SignalR-User-Agent`. Symptom of a missing header is `TypeError: Failed to fetch` in the browser console (preflight rejection); confirm with `curl -i -X OPTIONS <endpoint> -H "Access-Control-Request-Headers: <header>"` against the API.
- Security-headers middleware in `Infrastructure/Startup/UseCraftNowSecurityHeaders.cs` emits `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` (geolocation/mic/cam off), `X-Permitted-Cross-Domain-Policies: none`, and `Content-Security-Policy` (D4). The CSP is intentionally permissive on `script-src` to accommodate Next.js hydration; tighter nonce-based CSP is a deferred follow-up (see comment in file).

**Other**
- File uploads: 5MB cap, magic-byte sniffed (not just extension), allowed types jpg/jpeg/png/webp/pdf (already solid pre-audit; noted here for completeness).
- Banned users: blocked at login; `BanEnforcementMiddleware` rejects authenticated requests from banned users within the memory-cache TTL (~few seconds) and revokes refresh tokens on ban.
- Notification deep-links are now exclusively query-string-based (`/dashboard?tab=X&highlight={id}`) with row-level highlighting — no more dead `/jobs/{id}` or `/dashboard#booking-{id}` anchors (H6 + H7).

**Git-history caveat.** The repo's git history prior to the H2 pass contains an old `Admin:InitialPassword = "Admin123!"` blob. Anyone with a pre-fix clone can see it. If that password was ever used against a real deployment, rotate the admin account. See the **Secrets & local dev setup** section for the replacement flow.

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

### Rate-limit policies

Defined in `Infrastructure/Startup/AddCraftNowRateLimits.cs`. Policy names are referenced below on relevant endpoints.

| Policy | Purpose |
|---|---|
| `auth` | Login / refresh / forgot-password — per-IP, tight |
| `register` | Registration — per-IP, tighter still (M4) |
| `upload` | File upload — per-user |
| `messaging` | Send-message, presence heartbeat — per-user |
| `public-read` | Anonymous scrape surface like `/craftsmen/map` — per-IP (M2) |

### Auth
- `POST /api/v1/auth/register` — Register; returns `{ accessToken, refreshToken }`. Rate-limited under `register`.
- `POST /api/v1/auth/login` — Login (checks IsBanned); returns `{ accessToken, refreshToken }`. Rate-limited under `auth`.
- `POST /api/v1/auth/refresh` — Body `{ refreshToken }` → new pair. Rotates on use. Frontend auto-calls this on 401. Rate-limited under `auth`.
- `POST /api/v1/auth/logout` — Body `{ refreshToken }` → revokes server-side
- `POST /api/v1/auth/forgot-password` — Body `{ email }` → always 200 (prevents email enumeration). Rate-limited under `auth` per-IP **and** per-email (M3).
- `POST /api/v1/auth/reset-password` — Body `{ email, token, newPassword }`; revokes all refresh tokens + rotates `SecurityStamp` for the user
- `PATCH /api/v1/auth/profile` [Auth] — Update profile (inc. `serviceLocationQuery` for craftsmen). Rejects duplicate emails (H1); rejects non-http(s) URLs in `ProfilePhotoUrl` and `PortfolioUrls` (H9).
- `POST /api/v1/auth/change-password` [Auth] — Change password; revokes all refresh tokens + rotates `SecurityStamp`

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
