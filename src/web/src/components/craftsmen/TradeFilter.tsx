'use client';

import { TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_KEYS } from '@/lib/constants';
import { useLanguage } from '@/lib/i18n';
import { Chip } from '@/components/editorial/Chip';

interface TradeFilterProps {
  selected: TradeType | null;
  onSelect: (trade: TradeType | null) => void;
  /** Optional per-trade counts shown inline next to the label. */
  counts?: Partial<Record<TradeType | 'all', number>>;
}

/**
 * Horizontal trade chip filter. Hides scrollbar; chips wrap on mobile.
 * Uses the editorial `<Chip>` primitive so the active state matches the rest
 * of the redesign (inks in, everything else hairline).
 */
export function TradeFilter({ selected, onSelect, counts }: TradeFilterProps) {
  const { t } = useLanguage();

  return (
    <div className="scroll-row flex gap-2 overflow-x-auto pb-2">
      <Chip active={selected === null} onClick={() => onSelect(null)}>
        {t('trades.all')}
        {counts?.all !== undefined && (
          <span className="opacity-50 text-[11px]">{counts.all}</span>
        )}
      </Chip>
      {ALL_TRADES.map((trade) => (
        <Chip key={trade} active={selected === trade} onClick={() => onSelect(trade)}>
          {t(`trades.${TRADE_KEYS[trade]}`)}
          {counts?.[trade] !== undefined && (
            <span className="opacity-50 text-[11px]">{counts[trade]}</span>
          )}
        </Chip>
      ))}
    </div>
  );
}
