'use client';

import { TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_KEYS } from '@/lib/constants';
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
        className={`px-4 py-1.5 rounded-full text-xs font-semibold whitespace-nowrap transition-all duration-200 cursor-pointer ${
          selected === null
            ? 'bg-stone-900 text-white dark:bg-stone-100 dark:text-stone-900'
            : 'bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 text-stone-700 dark:text-stone-300 hover:border-stone-400'
        }`}
      >
        {t('trades.all')}
      </button>
      {ALL_TRADES.map((trade) => (
        <button
          key={trade}
          onClick={() => onSelect(trade)}
          className={`px-4 py-1.5 rounded-full text-xs font-medium whitespace-nowrap transition-all duration-200 cursor-pointer ${
            selected === trade
              ? 'bg-stone-900 text-white'
              : 'bg-white border border-stone-300 text-stone-700 hover:border-stone-400'
          }`}
        >
          {t(`trades.${TRADE_KEYS[trade]}`)}
        </button>
      ))}
    </div>
  );
}
