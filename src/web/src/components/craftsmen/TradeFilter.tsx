'use client';

import { TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { useLanguage } from '@/lib/i18n';

interface TradeFilterProps {
  selected: TradeType | null;
  onSelect: (trade: TradeType | null) => void;
}

export function TradeFilter({ selected, onSelect }: TradeFilterProps) {
  const { t } = useLanguage();

  return (
    <div className="flex gap-2 overflow-x-auto pb-2">
      <button
        onClick={() => onSelect(null)}
        className={`px-4 py-2 rounded-xl border text-sm font-medium whitespace-nowrap transition-all duration-300 cursor-pointer ${
          selected === null
            ? 'bg-amber-500/20 text-amber-400 border-amber-500/50'
            : 'bg-navy-800 text-slate-400 border-navy-600 hover:border-amber-500/30 hover:text-white'
        }`}
      >
        {t('trades.all')}
      </button>
      {ALL_TRADES.map((trade) => (
        <button
          key={trade}
          onClick={() => onSelect(trade)}
          className={`px-4 py-2 rounded-xl border text-sm font-medium whitespace-nowrap transition-all duration-300 cursor-pointer ${
            selected === trade
              ? 'bg-amber-500/20 text-amber-400 border-amber-500/50'
              : 'bg-navy-800 text-slate-400 border-navy-600 hover:border-amber-500/30 hover:text-white'
          }`}
        >
          {TRADE_ICONS[trade]} {t(`trades.${TRADE_KEYS[trade]}`)}
        </button>
      ))}
    </div>
  );
}
