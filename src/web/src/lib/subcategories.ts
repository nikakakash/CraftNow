import { TradeType } from './types';

export interface SubCategory {
  id: string;
  nameKey: string;
  icon: string;
  gradient: string;
  priceRange?: { min: number; max: number; unit?: string };
}

/**
 * Formats a subcategory's price range honestly:
 *   - fixed price (no unit):  "₾50–80"
 *   - per-unit (unit set):    "₾3–15/მ"  /  "₾25–50/მ²"
 * Never appends an hourly "/h" — these are per-job or per-unit prices, not
 * hourly rates (audit finding #6).
 */
export function formatSubPrice(pr?: SubCategory['priceRange']): string {
  if (!pr) return '';
  return `₾${pr.min}–${pr.max}${pr.unit ? `/${pr.unit}` : ''}`;
}

/**
 * Lowest "from" price for a trade's category teaser. Prefers fixed-price
 * services so the headline reflects a real per-job starting price rather than a
 * much smaller per-metre/㎡ unit rate (e.g. the old "from ₾3" was electrician
 * wiring at ₾3/მ, which read as a misleadingly cheap total). Falls back to
 * per-unit pricing only when a trade has no fixed-price services at all
 * (Finisher is entirely per-㎡), and then carries the unit so the figure can't
 * be mistaken for a job total.
 */
export function tradeFromPrice(subs: SubCategory[]): { value: number; unit?: string } | null {
  const priced = subs.filter((s) => s.priceRange);
  if (priced.length === 0) return null;
  const fixed = priced.filter((s) => !s.priceRange!.unit);
  const pool = fixed.length > 0 ? fixed : priced;
  const best = pool.reduce((lo, s) => (s.priceRange!.min < lo.priceRange!.min ? s : lo));
  return { value: best.priceRange!.min, unit: best.priceRange!.unit };
}

export const SUBCATEGORIES: Record<TradeType, SubCategory[]> = {
  [TradeType.Plumber]: [
    { id: 'kanalizacia', nameKey: 'subcategories.plumber.kanalizacia', icon: '🚰', gradient: 'from-blue-600/20 to-cyan-600/20', priceRange: { min: 50, max: 80 } },
    { id: 'bide', nameKey: 'subcategories.plumber.bide', icon: '🪠', gradient: 'from-blue-500/20 to-indigo-500/20', priceRange: { min: 60, max: 100 } },
    { id: 'nizhari', nameKey: 'subcategories.plumber.nizhari', icon: '🚿', gradient: 'from-cyan-500/20 to-blue-500/20', priceRange: { min: 40, max: 80 } },
    { id: 'unitazi', nameKey: 'subcategories.plumber.unitazi', icon: '🚽', gradient: 'from-sky-500/20 to-blue-500/20', priceRange: { min: 80, max: 100 } },
    { id: 'sifoni', nameKey: 'subcategories.plumber.sifoni', icon: '🔧', gradient: 'from-blue-400/20 to-cyan-400/20', priceRange: { min: 20, max: 40 } },
    { id: 'onkani', nameKey: 'subcategories.plumber.onkani', icon: '🚰', gradient: 'from-teal-500/20 to-cyan-500/20', priceRange: { min: 30, max: 60 } },
    { id: 'onkani-mili', nameKey: 'subcategories.plumber.onkaniMili', icon: '🔩', gradient: 'from-slate-500/20 to-blue-500/20', priceRange: { min: 20, max: 30 } },
    { id: 'tumbo', nameKey: 'subcategories.plumber.tumbo', icon: '💧', gradient: 'from-blue-600/20 to-sky-500/20', priceRange: { min: 80, max: 150 } },
    { id: 'arkos-vintili', nameKey: 'subcategories.plumber.arkosVintili', icon: '🔧', gradient: 'from-indigo-500/20 to-blue-500/20', priceRange: { min: 30, max: 50 } },
    { id: 'filtri', nameKey: 'subcategories.plumber.filtri', icon: '🥤', gradient: 'from-cyan-600/20 to-teal-500/20', priceRange: { min: 40, max: 80 } },
  ],
  [TradeType.Electrician]: [
    { id: 'sanatebi', nameKey: 'subcategories.electrician.sanatebi', icon: '💡', gradient: 'from-yellow-500/20 to-amber-500/20', priceRange: { min: 15, max: 40 } },
    { id: 'dazianebuli-wertili', nameKey: 'subcategories.electrician.dazianebuliWertili', icon: '🔌', gradient: 'from-amber-500/20 to-orange-500/20', priceRange: { min: 30, max: 60 } },
    { id: 'gamanawilebi-fari', nameKey: 'subcategories.electrician.gamanawilebisFari', icon: '⚡', gradient: 'from-yellow-600/20 to-amber-600/20', priceRange: { min: 60, max: 150 } },
    { id: 'gayvaniloba', nameKey: 'subcategories.electrician.gayvaniloba', icon: '🔌', gradient: 'from-orange-500/20 to-amber-500/20', priceRange: { min: 3, max: 15, unit: '\u10DB' } },
    { id: 'gazis-detektori', nameKey: 'subcategories.electrician.gazisDetektori', icon: '🛡️', gradient: 'from-red-500/20 to-amber-500/20', priceRange: { min: 30, max: 50 } },
  ],
  [TradeType.Carpenter]: [
    { id: 'karis-montaji', nameKey: 'subcategories.carpenter.karisMontaji', icon: '🚪', gradient: 'from-amber-700/20 to-orange-600/20', priceRange: { min: 70, max: 150 } },
    { id: 'panjris-charcho', nameKey: 'subcategories.carpenter.panjrisCharcho', icon: '🪟', gradient: 'from-yellow-700/20 to-amber-600/20', priceRange: { min: 40, max: 80 } },
    { id: 'samzareulos-karada', nameKey: 'subcategories.carpenter.samzareulosKarada', icon: '🗄️', gradient: 'from-orange-600/20 to-amber-700/20', priceRange: { min: 100, max: 300 } },
    { id: 'avejis-awyoba', nameKey: 'subcategories.carpenter.avejisAwyoba', icon: '🪑', gradient: 'from-amber-600/20 to-yellow-700/20', priceRange: { min: 30, max: 80 } },
    { id: 'parketi', nameKey: 'subcategories.carpenter.parketi', icon: '🪵', gradient: 'from-amber-800/20 to-orange-700/20', priceRange: { min: 8, max: 15, unit: '\u10DB\u00B2' } },
    { id: 'taro-karada', nameKey: 'subcategories.carpenter.taroKarada', icon: '📚', gradient: 'from-yellow-600/20 to-amber-700/20', priceRange: { min: 30, max: 60 } },
    { id: 'xis-restavracia', nameKey: 'subcategories.carpenter.xisRestavracia', icon: '🪚', gradient: 'from-orange-700/20 to-red-700/20', priceRange: { min: 50, max: 200 } },
    { id: 'aivani', nameKey: 'subcategories.carpenter.aivani', icon: '🏡', gradient: 'from-green-700/20 to-amber-700/20', priceRange: { min: 100, max: 300 } },
    { id: 'xis-kibeebi', nameKey: 'subcategories.carpenter.xisKibeebi', icon: '🪜', gradient: 'from-amber-600/20 to-orange-600/20', priceRange: { min: 200, max: 500 } },
    { id: 'tavkarida', nameKey: 'subcategories.carpenter.tavkarida', icon: '📏', gradient: 'from-yellow-800/20 to-amber-800/20', priceRange: { min: 5, max: 10, unit: '\u10DB' } },
  ],
  [TradeType.DrainCleaning]: [
    { id: 'trap-gawmenda', nameKey: 'subcategories.drainCleaning.trapGawmenda', icon: '🚿', gradient: 'from-teal-600/20 to-blue-500/20', priceRange: { min: 50, max: 80 } },
    { id: 'lejaki-gawmenda', nameKey: 'subcategories.drainCleaning.lejakiGawmenda', icon: '🔧', gradient: 'from-blue-500/20 to-teal-500/20', priceRange: { min: 80, max: 120 } },
    { id: 'staiaki-gawmenda', nameKey: 'subcategories.drainCleaning.staiakiGawmenda', icon: '🔩', gradient: 'from-teal-500/20 to-cyan-500/20', priceRange: { min: 80, max: 150 } },
    { id: 'bide-gawmenda', nameKey: 'subcategories.drainCleaning.bideGawmenda', icon: '🪠', gradient: 'from-blue-600/20 to-teal-600/20', priceRange: { min: 40, max: 60 } },
    { id: 'unitazi-gawmenda', nameKey: 'subcategories.drainCleaning.unitaziGawmenda', icon: '🚽', gradient: 'from-cyan-500/20 to-blue-500/20', priceRange: { min: 50, max: 80 } },
    { id: 'nizhari-gawmenda', nameKey: 'subcategories.drainCleaning.nizhariGawmenda', icon: '🚰', gradient: 'from-teal-400/20 to-blue-400/20', priceRange: { min: 40, max: 70 } },
    { id: 'pnevmatikuri', nameKey: 'subcategories.drainCleaning.pnevmatikuri', icon: '💨', gradient: 'from-blue-500/20 to-cyan-600/20', priceRange: { min: 100, max: 200 } },
    { id: 'gamorecxva', nameKey: 'subcategories.drainCleaning.gamorecxva', icon: '💧', gradient: 'from-cyan-600/20 to-teal-500/20', priceRange: { min: 80, max: 150 } },
    { id: 'wnevit', nameKey: 'subcategories.drainCleaning.wnevit', icon: '🌊', gradient: 'from-blue-600/20 to-cyan-500/20', priceRange: { min: 100, max: 200 } },
    { id: 'trosit', nameKey: 'subcategories.drainCleaning.trosit', icon: '🔗', gradient: 'from-teal-600/20 to-blue-600/20', priceRange: { min: 60, max: 120 } },
  ],
  [TradeType.Handyman]: [
    { id: 'sauna', nameKey: 'subcategories.handyman.sauna', icon: '🧖', gradient: 'from-purple-600/20 to-indigo-500/20', priceRange: { min: 500, max: 2000 } },
    { id: 'utilizacia', nameKey: 'subcategories.handyman.utilizacia', icon: '♻️', gradient: 'from-indigo-500/20 to-purple-500/20', priceRange: { min: 50, max: 150 } },
    { id: 'gadazidva', nameKey: 'subcategories.handyman.gadazidva', icon: '🚚', gradient: 'from-purple-500/20 to-violet-500/20', priceRange: { min: 100, max: 300 } },
    { id: 'saketebi', nameKey: 'subcategories.handyman.saketebi', icon: '🔐', gradient: 'from-indigo-600/20 to-purple-600/20', priceRange: { min: 30, max: 80 } },
    { id: 'shrederi', nameKey: 'subcategories.handyman.shrederi', icon: '📄', gradient: 'from-violet-500/20 to-indigo-500/20', priceRange: { min: 50, max: 100 } },
    { id: 'tv-montaji', nameKey: 'subcategories.handyman.tvMontaji', icon: '📺', gradient: 'from-purple-500/20 to-indigo-600/20', priceRange: { min: 30, max: 60 } },
  ],
  [TradeType.HVAC]: [
    { id: 'kondicioneri', nameKey: 'subcategories.hvac.kondicioneri', icon: '❄️', gradient: 'from-cyan-500/20 to-sky-500/20', priceRange: { min: 120, max: 200 } },
    { id: 'gamacxelebeli', nameKey: 'subcategories.hvac.gamacxelebeli', icon: '🔥', gradient: 'from-sky-500/20 to-cyan-600/20', priceRange: { min: 80, max: 120 } },
    { id: 'qvabi', nameKey: 'subcategories.hvac.qvabi', icon: '🏠', gradient: 'from-cyan-600/20 to-sky-600/20', priceRange: { min: 200, max: 400 } },
  ],
  [TradeType.Finisher]: [
    { id: 'kafel-metlakhi', nameKey: 'subcategories.finisher.kafelMetlakhi', icon: '🧱', gradient: 'from-rose-500/20 to-pink-500/20', priceRange: { min: 25, max: 50, unit: '\u10DB\u00B2' } },
    { id: 'shpaleris-gakvra', nameKey: 'subcategories.finisher.shpalerisGakvra', icon: '🖼️', gradient: 'from-pink-500/20 to-rose-500/20', priceRange: { min: 10, max: 20, unit: '\u10DB\u00B2' } },
    { id: 'retchva', nameKey: 'subcategories.finisher.retchva', icon: '🖌️', gradient: 'from-rose-400/20 to-pink-400/20', priceRange: { min: 8, max: 15, unit: '\u10DB\u00B2' } },
    { id: 'shebatgvra', nameKey: 'subcategories.finisher.shebatgvra', icon: '🪨', gradient: 'from-pink-400/20 to-rose-500/20', priceRange: { min: 12, max: 25, unit: '\u10DB\u00B2' } },
    { id: 'gipsokartoni', nameKey: 'subcategories.finisher.gipsokartoni', icon: '📐', gradient: 'from-rose-500/20 to-fuchsia-500/20', priceRange: { min: 20, max: 40, unit: '\u10DB\u00B2' } },
    { id: 'fasadi', nameKey: 'subcategories.finisher.fasadi', icon: '🏢', gradient: 'from-rose-600/20 to-pink-600/20', priceRange: { min: 40, max: 80, unit: '\u10DB\u00B2' } },
    { id: 'laminati', nameKey: 'subcategories.finisher.laminati', icon: '🟫', gradient: 'from-pink-500/20 to-fuchsia-500/20', priceRange: { min: 12, max: 25, unit: '\u10DB\u00B2' } },
  ],
};

export const TRADE_SLUGS: Record<string, TradeType> = {
  plumber: TradeType.Plumber,
  electrician: TradeType.Electrician,
  carpenter: TradeType.Carpenter,
  'drain-cleaning': TradeType.DrainCleaning,
  'handyman': TradeType.Handyman,
  'hvac': TradeType.HVAC,
  'finisher': TradeType.Finisher,
};

export const TRADE_TO_SLUG: Record<TradeType, string> = {
  [TradeType.Plumber]: 'plumber',
  [TradeType.Electrician]: 'electrician',
  [TradeType.Carpenter]: 'carpenter',
  [TradeType.DrainCleaning]: 'drain-cleaning',
  [TradeType.Handyman]: 'handyman',
  [TradeType.HVAC]: 'hvac',
  [TradeType.Finisher]: 'finisher',
};

export const TRADE_HERO_GRADIENTS: Record<TradeType, string> = {
  [TradeType.Plumber]: 'from-blue-600/30 to-cyan-600/10',
  [TradeType.Electrician]: 'from-amber-500/30 to-yellow-500/10',
  [TradeType.Carpenter]: 'from-amber-700/30 to-orange-600/10',
  [TradeType.DrainCleaning]: 'from-teal-600/30 to-blue-600/10',
  [TradeType.Handyman]: 'from-purple-600/30 to-indigo-500/10',
  [TradeType.HVAC]: 'from-cyan-500/30 to-sky-500/10',
  [TradeType.Finisher]: 'from-rose-500/30 to-pink-500/10',
};
