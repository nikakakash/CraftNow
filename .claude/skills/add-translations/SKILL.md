---
name: add-translations
description: "Add i18n translation keys to CraftNow's ka.ts, en.ts, AND ru.ts dictionaries (all three required)."
---

# Add Translations

## Gather Information

Ask the user for:
- Key path (e.g. `dashboard.stats.title`)
- Georgian text
- English text
- Russian text (REQUIRED -- every key must exist in all three dicts; see `.claude/rules/frontend.md`)

## Steps

1. **Edit `src/web/src/lib/i18n/dicts/ka.ts`** -- add the key at the correct nesting level, maintaining alphabetical order within sections where practical.

2. **Edit `src/web/src/lib/i18n/dicts/en.ts`** -- add the same key path with English text.

3. **Edit `src/web/src/lib/i18n/dicts/ru.ts`** -- add the same key path with Russian text. This is REQUIRED for every key. If the user did not supply Russian, ask for it (or provide a faithful translation) rather than leaving it to the en fallback.

## Rules

- Editorial redesign copy goes under the `cn.*` namespace (`cn.home.*`, `cn.ticker.*`, `cn.stats.*`).
- Editorial `cn.*` keys ALSO require Russian now (per `.claude/rules/frontend.md`). Note: the existing `cn.*` keys predate this rule and were ka+en only, so `ru.ts` may not have them yet — when you touch or add a `cn.*` key, add the ru entry too rather than propagating the old gap.
- Extensions of existing page namespaces (e.g. `craftsmanProfile.newField`) stay co-located with their peer keys, not under `cn.*`.
- Verify the key shape (nesting depth, sibling keys) matches across all edited files.
- `t()` returns the key string itself as fallback when missing -- so typos silently render the key path in the UI. Double-check key names.
