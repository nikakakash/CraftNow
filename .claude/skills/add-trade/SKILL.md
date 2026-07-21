---
name: add-trade
description: "Add a new TradeType to CraftNow across all required locations. Use when adding trades like Painter, Tiler, etc."
---

# Add New Trade

No DB migration needed -- trades are stored as native Postgres `int[]` on `AspNetUsers.TradeIds` with a GIN index.

## Gather Information

Ask the user for:
- Trade name (English + Georgian)
- Enum integer value (check `TradeType.cs` for the next available number)
- Lucide icon name (e.g. `Paintbrush`, `Wrench`)
- Icon color hex (e.g. `#8B5CF6`)
- Banner color (e.g. `from-violet-500 to-purple-600`)
- Subcategories with price ranges (name, nameKey, priceRange in GEL)
- Hero search keyword aliases (English + Georgian terms users might search)

## Checklist (every item is required)

1. **Backend enum:** `src/CraftNow.API/Models/Enums/TradeType.cs` -- append the new member with its integer value.

2. **Frontend enum:** `src/web/src/lib/types.ts` -- mirror the exact same enum value in the TypeScript `TradeType` enum.

3. **Constants:** `src/web/src/lib/constants.ts` -- add entry to ALL of these:
   - `TRADE_LABELS`
   - `TRADE_ICON_NAMES`
   - `TRADE_ICON_COLORS`
   - `TRADE_BANNER_COLORS`
   - `TRADE_ICONS` (emoji fallback)
   - `TRADE_KEYS`
   - Append to `ALL_TRADES` array

4. **Subcategories:** `src/web/src/lib/subcategories.ts` -- add:
   - `SUBCATEGORIES[TradeType.NewTrade]` array
   - Entry in `TRADE_SLUGS`
   - Entry in `TRADE_TO_SLUG`
   - Entry in `TRADE_HERO_GRADIENTS`

5. **Search keywords:** `src/web/src/lib/trade-search.ts` -- add keyword aliases so hero search resolves to the new trade.

6. **Trade icon:** `src/web/src/components/ui/TradeIcon.tsx` -- import the Lucide icon and add to `TRADE_LUCIDE_ICONS` map.

7. **Translations:** `src/web/src/lib/i18n/dicts/ka.ts`, `dicts/en.ts`, AND `dicts/ru.ts` (all three required) -- add entries in:
   - `trades` (trade name)
   - `tradeDescriptions` (one-liner description)
   - `subDescriptions` (per subcategory)
   - `subcategories` (subcategory names)

8. **Admin jobs page:** `src/web/src/app/admin/jobs/page.tsx` -- append to the hardcoded `TRADES` array (does NOT use `ALL_TRADES`).

## Verify

```bash
cd src/web && npx tsc --noEmit
dotnet build src/CraftNow.API
```

TypeScript exhaustiveness checks will catch any missed locations in switch statements.
