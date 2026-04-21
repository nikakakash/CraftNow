import { TradeType } from './types';

/**
 * Free-text → TradeType resolver used by the home-page hero search.
 *
 * The backend's `?search=` filter only matches craftsman FirstName/LastName,
 * so a naive pass-through for queries like "plumbing" or "ელექტრიკი" returns
 * zero results. This resolver inspects the query and, if it clearly refers
 * to one of our seven trades, returns the corresponding <see cref="TradeType"/>
 * so the caller can route to `?trade=N` instead of `?search=...`.
 *
 * Keywords are locale-agnostic on purpose — users mix languages freely (a
 * Georgian user often still types "plumber" in English), so every locale's
 * keywords are checked regardless of the current UI locale.
 *
 * Ordering matters: more specific phrases are tested before broader ones so
 * "drain cleaning" → DrainCleaning before "drain" (alone) → Plumber.
 */

interface TradeRule {
  trade: TradeType;
  keywords: string[];
}

// Order: most-specific first. The first rule whose keywords match wins.
const RULES: TradeRule[] = [
  // DrainCleaning — specific phrases first to beat the broader "drain" below.
  {
    trade: TradeType.DrainCleaning,
    keywords: [
      'drain clean', 'drain cleaning', 'clogged drain', 'sewer', 'sewage',
      'clog', 'blockage', 'unclog',
      // ka
      '\u10D9\u10D0\u10DC\u10D0\u10DA\u10D8\u10D6', '\u10D2\u10D0\u10EC\u10DB\u10D4\u10DC\u10D3\u10D0',
      '\u10E9\u10D0\u10EE\u10E0\u10D0\u10E1', '\u10E9\u10D0\u10EE\u10E0\u10D3\u10D4\u10D1',
      // ru
      '\u043A\u0430\u043D\u0430\u043B\u0438\u0437\u0430\u0446', '\u0437\u0430\u0441\u043E\u0440',
      '\u043F\u0440\u043E\u0447\u0438\u0441\u0442',
    ],
  },
  // HVAC — "ac" is dangerous (substring of many words), so prefer multi-char tokens.
  {
    trade: TradeType.HVAC,
    keywords: [
      'hvac', 'heating', 'heater', 'cooling', 'cooler',
      'air conditioner', 'air conditioning', 'air con',
      'boiler', 'furnace', 'thermostat',
      // ka
      '\u10D2\u10D0\u10D7\u10D1\u10DD\u10D1', '\u10D2\u10D0\u10D2\u10E0\u10D8\u10DA',
      '\u10D9\u10DD\u10DC\u10D3\u10D8\u10EA\u10D8\u10DD',
      '\u10E5\u10D5\u10D0\u10D1\u10D8', '\u10D2\u10D0\u10DB\u10D0\u10EA\u10EE\u10D4\u10DA',
      // ru
      '\u043A\u043E\u043D\u0434\u0438\u0446\u0438\u043E\u043D',
      '\u043E\u0442\u043E\u043F\u043B\u0435\u043D',
      '\u0432\u0435\u043D\u0442\u0438\u043B\u044F\u0446',
    ],
  },
  // Finisher
  {
    trade: TradeType.Finisher,
    keywords: [
      'tile', 'tiling', 'tiler',
      'paint', 'painter', 'painting',
      'wallpaper', 'plaster', 'plastering',
      'drywall', 'laminate', 'flooring', 'parquet',
      'finisher', 'finishing',
      'facade',
      // ka
      '\u10DB\u10DD\u10DE\u10D8\u10E0\u10D9\u10D4\u10D7', '\u10D9\u10D0\u10E4\u10D4\u10DA',
      '\u10E1\u10D0\u10E6\u10D4\u10D1', '\u10E8\u10DE\u10D0\u10DA\u10D4\u10E0',
      '\u10DB\u10D4\u10E2\u10DA\u10D0\u10EE', '\u10DB\u10DD\u10DE\u10D8\u10E0\u10D9',
      // ru
      '\u043F\u043B\u0438\u0442\u043A', '\u043F\u043E\u043A\u0440\u0430\u0441',
      '\u0448\u0442\u0443\u043A\u0430\u0442\u0443\u0440', '\u043C\u0430\u043B\u044F\u0440',
      '\u043B\u0430\u043C\u0438\u043D\u0430\u0442', '\u043E\u0431\u043E\u0438',
    ],
  },
  // Electrician
  {
    trade: TradeType.Electrician,
    keywords: [
      'electric', 'electrical', 'electrician',
      'wiring', 'wire', 'outlet', 'socket',
      'light fixture', 'light install', 'lighting',
      'breaker', 'fuse', 'circuit',
      // ka
      '\u10D4\u10DA\u10D4\u10E5\u10E2\u10E0', '\u10D2\u10D0\u10E7\u10D5\u10D0\u10DC\u10D8\u10DA\u10DD\u10D1',
      '\u10E1\u10D0\u10DC\u10D0\u10D7\u10D4\u10D1',
      // ru
      '\u044D\u043B\u0435\u043A\u0442\u0440', '\u0440\u043E\u0437\u0435\u0442\u043A',
      '\u043F\u0440\u043E\u0432\u043E\u0434',
    ],
  },
  // Carpenter
  {
    trade: TradeType.Carpenter,
    keywords: [
      'carpenter', 'carpentry', 'woodwork', 'woodworker',
      'door install', 'door repair', 'window frame',
      'furniture assembly', 'cabinet', 'shelf',
      // ka
      '\u10EE\u10D8\u10E1 \u10DD\u10E1\u10E2\u10D0\u10E2',
      '\u10D9\u10D0\u10E0\u10D8\u10E1', '\u10E4\u10D0\u10DC\u10EF\u10E0',
      '\u10D0\u10D5\u10D4\u10EF', '\u10DE\u10D0\u10E0\u10D9\u10D4\u10E2',
      // ru
      '\u043F\u043B\u043E\u0442\u043D\u0438\u043A', '\u0441\u0442\u043E\u043B\u044F\u0440',
      '\u0434\u0432\u0435\u0440', '\u043C\u0435\u0431\u0435\u043B',
    ],
  },
  // Handyman — broader catch-all category, mid priority.
  {
    trade: TradeType.Handyman,
    keywords: [
      'handyman', 'handy',
      'tv mount', 'tv install', 'tv wall',
      'moving', 'mover', 'move furniture',
      'lock', 'locksmith', 'key',
      'sauna',
      // ka
      '\u10E3\u10DC\u10D8\u10D5\u10D4\u10E0\u10E1\u10D0\u10DA',
      '\u10E1\u10D0\u10DB\u10D6\u10D0\u10E0\u10D4\u10E3\u10DA\u10DD',
      '\u10D2\u10D0\u10D3\u10D0\u10D6\u10D8\u10D3',
      '\u10E1\u10D0\u10E3\u10DC\u10D0',
      // ru
      '\u043F\u0435\u0440\u0435\u0435\u0437\u0434', '\u0437\u0430\u043C\u043E\u043A',
      '\u043C\u0443\u0436 \u043D\u0430 \u0447\u0430\u0441',
    ],
  },
  // Plumber — broad fallback including plain "drain" and water fixtures.
  {
    trade: TradeType.Plumber,
    keywords: [
      'plumb', 'plumber', 'plumbing',
      'pipe', 'faucet', 'tap',
      'toilet', 'sink', 'bathroom',
      'drain', 'water leak', 'leak', 'water heater',
      'bidet', 'shower',
      // ka
      '\u10E1\u10D0\u10DC\u10E2\u10D4\u10E5', '\u10DB\u10D8\u10DA\u10D8',
      '\u10DD\u10DC\u10E7\u10D0\u10DC\u10D8', '\u10D9\u10E0\u10D0\u10DC\u10D8',
      '\u10EC\u10E7\u10D0\u10DA\u10D8',
      '\u10E3\u10DC\u10D8\u10E2\u10D0\u10D6', '\u10DC\u10D8\u10DF\u10D0\u10E0\u10D8',
      // ru
      '\u0441\u0430\u043D\u0442\u0435\u0445\u043D\u0438\u043A', '\u0432\u043E\u0434\u043E\u043F\u0440\u043E\u0432\u043E\u0434',
      '\u0442\u0440\u0443\u0431', '\u043A\u0440\u0430\u043D', '\u0443\u043D\u0438\u0442\u0430\u0437',
    ],
  },
];

/**
 * Returns the matching <see cref="TradeType"/> when the query clearly refers
 * to one of our seven trades, otherwise null. Case-insensitive substring match.
 */
export function resolveTradeFromQuery(query: string): TradeType | null {
  const q = query.trim().toLowerCase();
  if (!q) return null;

  for (const rule of RULES) {
    if (rule.keywords.some((k) => q.includes(k.toLowerCase()))) {
      return rule.trade;
    }
  }
  return null;
}
