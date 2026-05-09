---
name: add-translations
description: "Add i18n translation keys to CraftNow's ka.ts and en.ts dictionaries."
---

# Add Translations

## Gather Information

Ask the user for:
- Key path (e.g. `dashboard.stats.title`)
- Georgian text
- English text
- Russian text (optional -- falls through to English if missing)

## Steps

1. **Edit `src/web/src/lib/i18n/dicts/ka.ts`** -- add the key at the correct nesting level, maintaining alphabetical order within sections where practical.

2. **Edit `src/web/src/lib/i18n/dicts/en.ts`** -- add the same key path with English text.

3. **If Russian text provided:** edit `src/web/src/lib/i18n/dicts/ru.ts`. Otherwise skip (the resolver in `language-context.tsx` falls through to English automatically).

## Rules

- Editorial redesign copy goes under the `cn.*` namespace (`cn.home.*`, `cn.ticker.*`, `cn.stats.*`).
- Russian gets NO new editorial keys -- only ka and en.
- Extensions of existing page namespaces (e.g. `craftsmanProfile.newField`) stay co-located with their peer keys, not under `cn.*`.
- Verify the key shape (nesting depth, sibling keys) matches across all edited files.
- `t()` returns the key string itself as fallback when missing -- so typos silently render the key path in the UI. Double-check key names.
