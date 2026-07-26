# CraftNow — Web (Next.js)

Customer-facing frontend for CraftNow, the craftsman booking marketplace for
Tbilisi. Georgian (ქართული) primary, English and Russian secondary. Currency
GEL (₾).

> **Read `AGENTS.md` first.** This app runs a non-standard Next.js (v16) — check
> `node_modules/next/dist/docs/` before relying on framework behaviour from
> older versions.

## Stack

- **Next.js 16** (App Router), React 19, TypeScript.
- Custom `t('key.path')` i18n — dictionaries in `src/lib/i18n/dicts/{ka,en,ru}.ts`.
  Every UI string must exist in **all three** dicts.
- Editorial design system (Aesop × Cereal × The Row) — CSS vars in
  `globals.css`, components in `src/components/editorial/`.
- Talks to the .NET API via `src/lib/api.ts` (never raw `fetch`).

## Develop

```bash
npm install
npm run dev            # http://localhost:3000
```

Set `NEXT_PUBLIC_API_URL` (API base) and `NEXT_PUBLIC_SITE_URL` (used by
sitemap/robots/canonicals) in `.env.local`. See `../../docs/env-vars.md`.

## Scripts

```bash
npm run dev            # dev server
npm run build          # production build (also type-checks; Next 16 does NOT lint on build)
npm run start          # serve the production build
npm run i18n:check     # verify ka/en/ru dictionary parity (CI-friendly)
npx tsc --noEmit       # standalone type-check
```

## Conventions

See `.claude/rules/frontend.md` for the full list. Highlights:

- `'use client'` on any component with hooks/state/handlers; wrap
  `useSearchParams()` pages in `<Suspense>`.
- Use `t('key')` for all UI text — never hardcode Georgian/Russian.
- Use the shared utilities (`imageUrl`, `isSafeRedirect`, `formatDate`,
  `timeAgo`, `formatGEL`, `getInitials`) — don't reimplement them.
- Public pages should server-render a real `<h1>` + intro (put it in the Suspense
  fallback if the interactive body is gated on `useSearchParams`).

## Deploy

Deployed on **Railway** alongside the API. See `../../docs/deploy-to-railway.md`
and `../../docs/deployment-checklist.md`.
