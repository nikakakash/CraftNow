import { TradeType } from './types';

export interface SubCategory {
  id: string;
  nameKey: string;
  icon: string;
  gradient: string;
}

export const SUBCATEGORIES: Record<TradeType, SubCategory[]> = {
  [TradeType.Plumber]: [
    { id: 'kanalizacia', nameKey: 'subcategories.plumber.kanalizacia', icon: '🚰', gradient: 'from-blue-600/20 to-cyan-600/20' },
    { id: 'bide', nameKey: 'subcategories.plumber.bide', icon: '🪠', gradient: 'from-blue-500/20 to-indigo-500/20' },
    { id: 'nizhari', nameKey: 'subcategories.plumber.nizhari', icon: '🚿', gradient: 'from-cyan-500/20 to-blue-500/20' },
    { id: 'unitazi', nameKey: 'subcategories.plumber.unitazi', icon: '🚽', gradient: 'from-sky-500/20 to-blue-500/20' },
    { id: 'sifoni', nameKey: 'subcategories.plumber.sifoni', icon: '🔧', gradient: 'from-blue-400/20 to-cyan-400/20' },
    { id: 'onkani', nameKey: 'subcategories.plumber.onkani', icon: '🚰', gradient: 'from-teal-500/20 to-cyan-500/20' },
    { id: 'onkani-mili', nameKey: 'subcategories.plumber.onkaniMili', icon: '🔩', gradient: 'from-slate-500/20 to-blue-500/20' },
    { id: 'tumbo', nameKey: 'subcategories.plumber.tumbo', icon: '💧', gradient: 'from-blue-600/20 to-sky-500/20' },
    { id: 'arkos-vintili', nameKey: 'subcategories.plumber.arkosVintili', icon: '🔧', gradient: 'from-indigo-500/20 to-blue-500/20' },
    { id: 'filtri', nameKey: 'subcategories.plumber.filtri', icon: '🥤', gradient: 'from-cyan-600/20 to-teal-500/20' },
  ],
  [TradeType.Electrician]: [
    { id: 'sanatebi', nameKey: 'subcategories.electrician.sanatebi', icon: '💡', gradient: 'from-yellow-500/20 to-amber-500/20' },
    { id: 'dazianebuli-wertili', nameKey: 'subcategories.electrician.dazianebuliWertili', icon: '🔌', gradient: 'from-amber-500/20 to-orange-500/20' },
    { id: 'gamanawilebi-fari', nameKey: 'subcategories.electrician.gamanawilebisFari', icon: '⚡', gradient: 'from-yellow-600/20 to-amber-600/20' },
    { id: 'gayvaniloba', nameKey: 'subcategories.electrician.gayvaniloba', icon: '🔌', gradient: 'from-orange-500/20 to-amber-500/20' },
    { id: 'gazis-detektori', nameKey: 'subcategories.electrician.gazisDetektori', icon: '🛡️', gradient: 'from-red-500/20 to-amber-500/20' },
  ],
  [TradeType.Carpenter]: [
    { id: 'karis-montaji', nameKey: 'subcategories.carpenter.karisMontaji', icon: '🚪', gradient: 'from-amber-700/20 to-orange-600/20' },
    { id: 'panjris-charcho', nameKey: 'subcategories.carpenter.panjrisCharcho', icon: '🪟', gradient: 'from-yellow-700/20 to-amber-600/20' },
    { id: 'samzareulos-karada', nameKey: 'subcategories.carpenter.samzareulosKarada', icon: '🗄️', gradient: 'from-orange-600/20 to-amber-700/20' },
    { id: 'avejis-awyoba', nameKey: 'subcategories.carpenter.avejisAwyoba', icon: '🪑', gradient: 'from-amber-600/20 to-yellow-700/20' },
    { id: 'parketi', nameKey: 'subcategories.carpenter.parketi', icon: '🪵', gradient: 'from-amber-800/20 to-orange-700/20' },
    { id: 'taro-karada', nameKey: 'subcategories.carpenter.taroKarada', icon: '📚', gradient: 'from-yellow-600/20 to-amber-700/20' },
    { id: 'xis-restavracia', nameKey: 'subcategories.carpenter.xisRestavracia', icon: '🪚', gradient: 'from-orange-700/20 to-red-700/20' },
    { id: 'aivani', nameKey: 'subcategories.carpenter.aivani', icon: '🏡', gradient: 'from-green-700/20 to-amber-700/20' },
    { id: 'xis-kibeebi', nameKey: 'subcategories.carpenter.xisKibeebi', icon: '🪜', gradient: 'from-amber-600/20 to-orange-600/20' },
    { id: 'tavkarida', nameKey: 'subcategories.carpenter.tavkarida', icon: '📏', gradient: 'from-yellow-800/20 to-amber-800/20' },
  ],
  [TradeType.DrainCleaning]: [
    { id: 'trap-gawmenda', nameKey: 'subcategories.drainCleaning.trapGawmenda', icon: '🚿', gradient: 'from-teal-600/20 to-blue-500/20' },
    { id: 'lejaki-gawmenda', nameKey: 'subcategories.drainCleaning.lejakiGawmenda', icon: '🔧', gradient: 'from-blue-500/20 to-teal-500/20' },
    { id: 'staiaki-gawmenda', nameKey: 'subcategories.drainCleaning.staiakiGawmenda', icon: '🔩', gradient: 'from-teal-500/20 to-cyan-500/20' },
    { id: 'bide-gawmenda', nameKey: 'subcategories.drainCleaning.bideGawmenda', icon: '🪠', gradient: 'from-blue-600/20 to-teal-600/20' },
    { id: 'unitazi-gawmenda', nameKey: 'subcategories.drainCleaning.unitaziGawmenda', icon: '🚽', gradient: 'from-cyan-500/20 to-blue-500/20' },
    { id: 'nizhari-gawmenda', nameKey: 'subcategories.drainCleaning.nizhariGawmenda', icon: '🚰', gradient: 'from-teal-400/20 to-blue-400/20' },
    { id: 'pnevmatikuri', nameKey: 'subcategories.drainCleaning.pnevmatikuri', icon: '💨', gradient: 'from-blue-500/20 to-cyan-600/20' },
    { id: 'gamorecxva', nameKey: 'subcategories.drainCleaning.gamorecxva', icon: '💧', gradient: 'from-cyan-600/20 to-teal-500/20' },
    { id: 'wnevit', nameKey: 'subcategories.drainCleaning.wnevit', icon: '🌊', gradient: 'from-blue-600/20 to-cyan-500/20' },
    { id: 'trosit', nameKey: 'subcategories.drainCleaning.trosit', icon: '🔗', gradient: 'from-teal-600/20 to-blue-600/20' },
  ],
  [TradeType.Handyman]: [
    { id: 'sauna', nameKey: 'subcategories.handyman.sauna', icon: '🧖', gradient: 'from-purple-600/20 to-indigo-500/20' },
    { id: 'utilizacia', nameKey: 'subcategories.handyman.utilizacia', icon: '♻️', gradient: 'from-indigo-500/20 to-purple-500/20' },
    { id: 'gadazidva', nameKey: 'subcategories.handyman.gadazidva', icon: '🚚', gradient: 'from-purple-500/20 to-violet-500/20' },
    { id: 'saketebi', nameKey: 'subcategories.handyman.saketebi', icon: '🔐', gradient: 'from-indigo-600/20 to-purple-600/20' },
    { id: 'shrederi', nameKey: 'subcategories.handyman.shrederi', icon: '📄', gradient: 'from-violet-500/20 to-indigo-500/20' },
    { id: 'tv-montaji', nameKey: 'subcategories.handyman.tvMontaji', icon: '📺', gradient: 'from-purple-500/20 to-indigo-600/20' },
  ],
  [TradeType.HVAC]: [
    { id: 'kondicioneri', nameKey: 'subcategories.hvac.kondicioneri', icon: '❄️', gradient: 'from-cyan-500/20 to-sky-500/20' },
    { id: 'gamacxelebeli', nameKey: 'subcategories.hvac.gamacxelebeli', icon: '🔥', gradient: 'from-sky-500/20 to-cyan-600/20' },
    { id: 'qvabi', nameKey: 'subcategories.hvac.qvabi', icon: '🏠', gradient: 'from-cyan-600/20 to-sky-600/20' },
  ],
};

export const TRADE_SLUGS: Record<string, TradeType> = {
  plumber: TradeType.Plumber,
  electrician: TradeType.Electrician,
  carpenter: TradeType.Carpenter,
  'drain-cleaning': TradeType.DrainCleaning,
  'handyman': TradeType.Handyman,
  'hvac': TradeType.HVAC,
};

export const TRADE_TO_SLUG: Record<TradeType, string> = {
  [TradeType.Plumber]: 'plumber',
  [TradeType.Electrician]: 'electrician',
  [TradeType.Carpenter]: 'carpenter',
  [TradeType.DrainCleaning]: 'drain-cleaning',
  [TradeType.Handyman]: 'handyman',
  [TradeType.HVAC]: 'hvac',
};

export const TRADE_HERO_GRADIENTS: Record<TradeType, string> = {
  [TradeType.Plumber]: 'from-blue-600/30 to-cyan-600/10',
  [TradeType.Electrician]: 'from-amber-500/30 to-yellow-500/10',
  [TradeType.Carpenter]: 'from-amber-700/30 to-orange-600/10',
  [TradeType.DrainCleaning]: 'from-teal-600/30 to-blue-600/10',
  [TradeType.Handyman]: 'from-purple-600/30 to-indigo-500/10',
  [TradeType.HVAC]: 'from-cyan-500/30 to-sky-500/10',
};
