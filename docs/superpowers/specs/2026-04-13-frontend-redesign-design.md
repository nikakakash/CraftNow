# CraftNow Frontend Redesign — Design Spec

**Date:** 2026-04-13
**Scope:** Visual reskin + layout improvements (frontend only, no backend changes)
**Goal:** Replace the current dark glassmorphism UI with a warm, approachable, professional design that doesn't look AI-generated.

---

## 1. Design Direction

**Personality:** Warm & Approachable — light mode with warm cream tones, white cards, charcoal text, amber accents. Feels local and trustworthy, not corporate or template-y.

**What changes:**
- Dark navy glassmorphism → warm cream light mode
- Emoji icons → Lucide React icons
- Rough spacing/typography → polished type scale with proper hierarchy
- Cluttered layouts → cleaner information architecture
- Generic glass components → purpose-built card patterns

**What stays:**
- All existing pages and routes
- Navigation structure (flat, all top-level links)
- All API integrations and data flow
- SignalR chat, auth context, i18n system
- Bilingual support (Georgian primary, English secondary)

---

## 2. Color Palette

### Backgrounds
| Token | Value | Usage |
|-------|-------|-------|
| bg-page | `#FFFDF7` | Page background (warm cream) |
| bg-card | `#FFFFFF` | Card surfaces |
| bg-subtle | `#FFF9ED` | Subtle sections (how it works, alternating) |
| bg-muted | `#F5F0E8` | Tags, badges, secondary surfaces |
| bg-dark | `#1C1917` | Navbar, CTA sections, footer |

### Text
| Token | Value | Usage |
|-------|-------|-------|
| text-primary | `#1C1917` | Headings (stone-900) |
| text-body | `#44403C` | Body text (stone-700) |
| text-secondary | `#78716C` | Secondary, metadata (stone-500) |
| text-disabled | `#A8A29E` | Disabled, placeholder (stone-400) |

### Accent
| Token | Value | Usage |
|-------|-------|-------|
| accent-primary | `#F59E0B` | Primary accent, CTA buttons, active states (amber-500) |
| accent-hover | `#D97706` | Hover state for accent (amber-600) |
| accent-light | `#FEF3C7` | Light accent backgrounds (amber-100) |
| accent-tint | `#FFFBEB` | Very light accent wash (amber-50) |

### Semantic
| Token | Value | Usage |
|-------|-------|-------|
| success | `#16A34A` | Completed, available, accept (green-600) |
| error | `#DC2626` | Rejected, cancelled, decline (red-600) |
| info | `#2563EB` | In progress, verified badge (blue-600) |
| warning | `#D97706` | Pending status (amber-600) |

### Borders
| Token | Value | Usage |
|-------|-------|-------|
| border-default | `#e8e2d6` | Card borders, dividers |
| border-input | `#d6d3d1` | Form input borders (stone-300) |
| border-focus | `#F59E0B` | Focus ring color |

---

## 3. Typography

### Font Families
- **Georgian (default):** `'Noto Sans Georgian', system-ui, sans-serif`
- **English:** `'Inter', system-ui, sans-serif`
- Font family switches based on the active language in `useLanguage()` context

### Type Scale
| Level | Size | Weight | Usage |
|-------|------|--------|-------|
| Hero | 36-48px | 800 (extrabold) | Homepage hero headline |
| Page title | 20-24px | 700 (bold) | Page headings |
| Section title | 18-20px | 700 (bold) | Section headings |
| Card title | 14-16px | 600 (semibold) | Card headings, names |
| Body | 15px | 400 (regular) | Body text |
| Meta | 13px | 500 (medium) | Metadata, secondary info |
| Small | 11px | 500-600 | Labels, badges, timestamps |
| Label | 11px | 600 (uppercase, letter-spacing: 1-2px) | Section labels |

---

## 4. Component Specifications

### 4.1 Buttons

**Primary:** `bg-stone-900 text-white` — dark, confident. Hover: `bg-stone-800`. Border-radius: 10px.
**Secondary:** `bg-white border-1.5 border-stone-300 text-stone-900`. Hover: `bg-stone-50`.
**Accent CTA:** `bg-amber-500 text-stone-900 font-bold`. Hover: `bg-amber-600`. Used sparingly for key conversion actions (Sign Up, Register as Craftsman).
**Danger:** `bg-red-50 text-red-600`. Hover: `bg-red-100`.
**Ghost:** `text-stone-500`. Hover: `text-stone-900`.

Sizes: sm (px-3 py-1.5 text-xs), md (px-5 py-2.5 text-sm), lg (px-7 py-3 text-base).

### 4.2 Cards

- Background: white
- Border: 1px solid `#e8e2d6`
- Border-radius: 14px
- Shadow: `0 1px 3px rgba(0,0,0,0.04)` (very subtle)
- Hover (where clickable): `shadow-md`, slight border darken, `translateY(-1px)`
- No glassmorphism, no backdrop-blur

### 4.3 Inputs

- Background: white
- Border: 1.5px solid stone-300
- Border-radius: 10px
- Padding: 10px 14px
- Focus: border-amber-500, ring `0 0 0 3px rgba(245,158,11,0.15)`
- Label: text-sm font-medium text-stone-700, above input with 4px gap
- Placeholder: text-stone-400
- Error: border-red-500, ring red

### 4.4 Status Badges

Inline pill badges with semantic colors:
- **Pending:** `bg-amber-50 text-amber-600`
- **Accepted/In Progress:** `bg-blue-50 text-blue-600`
- **Completed:** `bg-green-50 text-green-600`
- **Rejected/Cancelled:** `bg-red-50 text-red-600`

Style: `px-2 py-0.5 rounded-full text-[10px] font-semibold`

### 4.5 Trade Icons

Replace all emoji usage with Lucide React icons. Each trade gets:
- A Lucide icon component
- A soft tinted background color (unique per trade)
- A matching stroke color

| Trade | Lucide Icon | Background | Stroke |
|-------|-------------|------------|--------|
| Plumbing | `Droplets` | `#FEF3C7` (amber-100) | `#D97706` |
| Electrical | `Zap` | `#DBEAFE` (blue-100) | `#2563EB` |
| Carpentry | `Hammer` | `#FEE2E2` (red-100) | `#DC2626` |
| HVAC | `Thermometer` | `#F3E8FF` (purple-100) | `#7C3AED` |
| Handyman | `Wrench` | `#D1FAE5` (green-100) | `#16A34A` |
| Drain Cleaning | `Pipette` | `#FEF9C3` (yellow-100) | `#CA8A04` |

Icon containers: 36-44px square, rounded-lg (8-10px radius), centered icon at 16-20px.

### 4.6 Navbar

- Background: `#1C1917` (stone-900) — dark navbar contrasts the warm cream body
- Fixed top, z-40
- Logo: Amber square (rounded-lg) with "C" + "CraftNow" text in white
- Nav links: stone-400 default, amber-500 when active
- Active indicator: text color only, no underline
- Right side: language toggle, message icon (with red unread dot), user avatar (amber circle with initials)
- Mobile: hamburger menu, slide-out panel from right with same dark background

### 4.7 Footer

- Background: `#0f0f0f` (near-black)
- Single row: copyright left, link group right
- Links: stone-500, hover stone-300
- Minimal — no multi-column layout
- Hidden on admin and messages pages (same as current)

### 4.8 Modal

- Backdrop: black/40 (no blur)
- Content: white card, rounded-2xl, max-w-lg
- Sticky header with title + close button (X icon)
- Animate: scale-in from 0.95 + fade

---

## 5. Page-Specific Layout Changes

### 5.1 Homepage

**Hero:**
- Remove full-viewport gradient, decorative blur circles, bouncing scroll indicator
- Centered layout: uppercase label ("Tbilisi's trusted craftsmen") → headline (2-line, extrabold) → subtitle → search bar → trust signals row
- Background: subtle gradient from cream to light amber `linear-gradient(180deg, #FFFDF7, #FFF9ED)`
- Padding: generous but not full-screen (py-12 to py-16)

**Trade Categories:**
- Section title + subtitle centered
- 3x2 grid of white cards with Lucide icon in tinted container + trade name + craftsman count
- No gradients on cards, no glass effects

**How It Works:**
- Background: `#FFF9ED` (subtle section)
- 3-column grid with numbered dark circles (1, 2, 3) + title + description
- No emoji, no GlassCard wrappers

**Featured Craftsmen:**
- Section header: title left + "View all →" link right
- 3-column grid of CraftsmanCard (see below)

**CTA:**
- Dark section (`#1C1917`) for contrast
- Centered: headline + subtitle + amber CTA button
- Targets craftsmen recruitment

### 5.2 Craftsmen Browse

**Page Header:**
- Page title ("Find craftsmen") + subtitle
- Search input with Lucide search icon + sort dropdown on same row
- Trade filter: horizontal pill chips, dark fill when active, light border when inactive

**Results:**
- Result count text above grid
- 3-column grid of CraftsmanCard components

**CraftsmanCard:**
- Header: short gradient banner (trade-colored, ~40-48px height)
- Avatar: 40-44px circle overlapping banner, white border, initials or photo
- Favorite heart: positioned in banner top-right corner
- Info: name + verified badge (blue check) + availability dot (green/red) + trade + location
- Rating: star icon + score + count + starting price (right-aligned)
- Actions: "View Profile" button (dark, full-width flex) + phone icon button

### 5.3 Services Pages

**Services Index (`/services`):**
- Same 3x2 grid pattern as homepage trade categories but larger cards
- Each links to `/services/[trade]`

**Service Detail (`/services/[trade]`):**
- Page title with trade icon
- Subcategory grid — white cards with subcategory name, icon, price range
- Clicking subcategory expands inline form (description, photos, address, phone, date)
- Form uses new input styles (white bg, stone borders, amber focus)

### 5.4 Dashboard

**Header:**
- Personalized greeting: "Good morning, {name}" + subtitle
- No emoji

**Stats:**
- 4-column grid of white stat cards
- Each card: label (top) + colored icon badge (top-right) + big number + trend/detail text
- Icon badges: 28px square, rounded-lg, soft tinted background matching semantic color

**Tabs:**
- Simple underline tabs at bottom of stats section
- Active: stone-900 text + 2px bottom border
- Inactive: stone-400 text

**Order/Job Rows:**
- Horizontal white cards, single-line layout
- Trade icon (in tinted container) + description + status badge + action buttons
- Pending: Accept (green) + Decline (red) buttons
- In Progress: Details button (dark)
- Completed: star rating display + price earned

### 5.5 Jobs Page

**Layout mirrors Craftsmen Browse:**
- Page title + subtitle
- Search + trade filter chips
- Job cards in list or grid

**JobRequestCard:**
- White card with trade icon + title + subcategory tag + status badge
- Description (2-3 line clamp)
- Budget in amber + bid count + time ago
- Clean horizontal layout

### 5.6 Messages Page

- Keep existing chat layout structure
- Restyle: white conversation list on cream background, active conversation highlighted with amber-50
- Message bubbles: sent = stone-900 (dark) with white text, received = white with stone border
- Input bar: white bg, stone border, amber send button

### 5.7 Auth Pages (Login/Register)

- Centered card on cream background
- White card, rounded-2xl, subtle shadow
- Clean form with new input styles
- Primary submit button (dark)
- Links in amber

### 5.8 Admin Panel

- Apply same color system (cream bg, white cards, stone text)
- Data tables: clean borders, alternating row subtle background
- Stats cards: same pattern as dashboard
- Keep same page structure and functionality

### 5.9 Settings, Favorites, Contact, FAQ, About, Terms, Privacy

- Apply new color system and typography consistently
- No structural changes needed — these are simple content pages

---

## 6. Animation & Interaction

### Remove
- `animate-glow-pulse` (glowing amber effect)
- Glassmorphism hover effects (backdrop-blur transitions)
- Stagger classes (`.stagger-1` through `.stagger-4`) — used sparingly if at all
- `page-glow` background effect

### Keep (Refined)
- `fadeIn` (0.3s, used for page/section entrance)
- `slideUp` (0.3s, subtle 10px — reduced from 20px)
- `scaleIn` (0.2s, for modals)

### New
- Card hover: `translateY(-1px)` + shadow increase, 0.2s ease
- Button hover: slight darken + scale(1.01), 0.15s ease
- Tab underline: width transition 0.2s
- Favorite heart: scale bounce on toggle (0.2s spring)
- Status badge: no animation (static)

### Principle
Animations should be felt, not seen. Subtle, fast (0.15-0.3s), purposeful. No decorative animations.

---

## 7. Dependencies

### Add
- `lucide-react` — icon library (~150KB tree-shaken, only imports what's used)
- `@fontsource/inter` — Inter font (self-hosted, ~100KB for needed weights)

### Remove
- No dependencies removed (current stack is already minimal)

### Keep
- Tailwind CSS v4, Next.js 16, React 19, SignalR, all existing deps

---

## 8. CSS Architecture

### globals.css Changes
- Remove all navy-* custom color definitions
- Remove `.glass`, `.glass-hover` classes
- Remove `.page-glow` background
- Remove emoji-related styling
- Remove custom scrollbar styling (or restyle for light theme)
- Add new color tokens as CSS custom properties
- Add new animation keyframes (refined versions)
- Add utility classes for new card, badge, and button patterns
- Update `<select>` and `<option>` styling for light theme
- Update focus ring to amber

### Tailwind Approach
- Use Tailwind utilities directly in components (consistent with current approach)
- Define color tokens in globals.css as CSS variables, reference via Tailwind's arbitrary value syntax or extend config
- No component CSS files — all styling through Tailwind classes in JSX

---

## 9. i18n Impact

- All existing translation keys stay
- Font family switching: add logic to `useLanguage()` or body class to swap between Inter (en) and Noto Sans Georgian (ka)
- No new translation keys needed for the reskin itself
- Trust signal text on homepage ("120+ verified pros" etc.) needs translation keys if not already present

---

## 10. Files Changed

Every file in `src/web/src/` that contains visual markup will be touched. The major categories:

1. **globals.css** — full rewrite of design tokens and utility classes
2. **components/ui/** — all UI primitives (Button, Input, Select, Textarea, Modal, GlassCard→Card, Spinner, StarRating, StatusBadge, EmptyState)
3. **components/layout/** — Navbar, Footer, MobileMenu
4. **components/craftsmen/** — CraftsmanCard, TradeFilter, BookingForm
5. **components/jobs/** — JobRequestCard, BidCard, BidForm
6. **components/dashboard/** — BookingRow, JobRequestRow, StatsOverview, DashboardTabs
7. **components/services/** — ServiceRequestForm
8. **app/page.tsx** — Homepage
9. **app/*/page.tsx** — All route pages (auth, craftsmen, dashboard, jobs, messages, services, settings, favorites, admin/*)
10. **lib/constants.ts** — Replace TRADE_ICONS emoji mapping with Lucide component references
11. **package.json** — Add lucide-react, @fontsource/inter

GlassCard component gets renamed/refactored to just Card with the new styling.

---

## 11. Out of Scope

- Backend API changes
- New features or pages
- Database migrations
- Test changes (unless component imports change)
- Mobile app
- Performance optimization (beyond removing unnecessary animation overhead)
