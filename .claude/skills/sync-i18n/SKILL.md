---
name: sync-i18n
description: "Use when adding or changing any UI text, before opening a PR, or when Georgian/Russian strings render as raw key paths or fall through to English — checks that every i18n key exists in all three dicts (ka, en, ru)."
---

# Sync i18n

Enforces the rule in `.claude/rules/frontend.md`: **every translation key must exist in all three dictionaries** (`ka`, `en`, `ru`). Missing keys silently fall through to English (or render the key path), so drift is invisible in the UI. This skill runs a report-only checker — it never writes to the dicts.

## When to use

- After adding or editing keys in `src/web/src/lib/i18n/dicts/{ka,en,ru}.ts`
- After running `/add-translations` or `/add-trade` (both touch the dicts)
- Before opening a PR (pair with `/verify-build`)
- When a string shows up in the wrong language or as a literal `some.key.path`

## Run

```bash
cd src/web && npm run i18n:check
```

(Equivalent: `node scripts/check-i18n.mjs`. Uses the installed `typescript` to transpile-and-load each dict — no extra dependency, no network.)

## Interpret the output

- **PASS, exit 0** — all three dicts have identical key sets. Nothing to do.
- **FAIL, exit 1** — prints, per locale, every key present in *some* dict but missing from that one:

  ```
  ✗ ru: 979 keys, MISSING 1:
      - dashboard.stats.newLabel
  ```

## Fix a gap

The checker is report-only by design — **you** supply real translations, never a machine stub left to ship.

1. For each `✗ <locale>` line, open `src/web/src/lib/i18n/dicts/<locale>.ts`.
2. Add each missing key at the **same nesting path** as its siblings in the other dicts (match the key shape exactly).
3. Re-run `npm run i18n:check` until it reports PASS.

## Notes

- Comparison is symmetric: a key unique to one dict shows up as "missing" in the other two — so both accidental additions and omissions surface.
- A path counts as one key at its leaf (a string value). Structural mismatches (object in one dict, string in another) surface as differing leaf paths.
