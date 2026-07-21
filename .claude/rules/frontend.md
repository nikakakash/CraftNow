---
globs: ["src/web/**"]
description: "Next.js frontend coding conventions"
---

# Frontend Conventions

## Basics
- App Router -- pages in `src/app/`. `'use client'` on any component with hooks, state, or event handlers.
- Pages using `useSearchParams()` need a `<Suspense>` wrapper.

## API Calls
- Always use `api.{namespace}.{method}()` from `lib/api.ts` -- never raw fetch.
- Errors throw `ApiError` with `.message` (user-safe), `.detail` (log only), `.status`, `.isCanned`.
- Localized errors: `const errMsg = useErrorMessage(); ... catch (err) { setError(errMsg(err)); }`

## i18n
- `const { t } = useLanguage();` -- use `t('key.path')` for ALL UI text.
- NEVER hardcode Georgian or Russian strings in JSX.
- **Any UI text you add MUST have a corresponding translation in every language.** When you add or change a key, update ALL THREE dicts in the same change: `lib/i18n/dicts/ka.ts`, `en.ts`, AND `ru.ts` — never leave Russian to fall through to English. A key that exists in one dict but not the others is an incomplete change.
- Editorial redesign copy goes under `cn.*` namespace.
- `t()` returns the key itself as fallback for missing keys -- don't rely on `t('x') !== 'x'` checks.

## Utilities (always use these, never DIY)
- `imageUrl(url)` -- prepends API host, refuses non-http(s) schemes
- `isSafeRedirect(url)` -- guards query-param-derived redirects (relative same-origin only)
- `formatDate(iso)` / `timeAgo(iso, locale)` -- handles UTC normalization
- `formatGEL(amount)` -- currency formatting
- `getInitials(name)` -- avatar fallback

## Design System
- Warm light theme: cream `#FFFDF7`, stone palette, amber `#f59e0b` accents. Dark mode via `dark:` variants.
- CSS variables: `var(--ink)`, `var(--paper)`, `var(--accent)`, `var(--line-soft)`, `var(--muted)`
- Borders: `1px solid var(--line-soft)` or `1.5px solid var(--ink)`. NO box shadows on cards.
- NO glassmorphism. Icons: Lucide (`lucide-react`), NOT emoji.
- Headlines: `.serif` class + `clamp(...)` + `letterSpacing: '-0.02em'`. Last word in italic + `color: var(--accent)`.
- Editorial components in `components/editorial/` -- reach for Kicker, SectionHead, Reveal, Photo, Stars, Ornament, Chip, CraftsmanCard, ProRow first.
- Container max-width: 1320px (not 1360).

## Fonts
- **Instrument Serif** (headlines, italic accent) -- `--font-serif`
- **Inter Tight** (body) -- `--font-sans`
- **JetBrains Mono** (kickers, stats, data) -- `--font-mono`
- Georgian fallback: Noto Sans/Serif Georgian. On `body.lang-ka` the `.serif` class swaps to Noto Serif Georgian.
