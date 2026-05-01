'use client';

import { useEffect, useRef } from 'react';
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
 * Single-row trade chip filter. Chips horizontally scroll when they overflow
 * the container — the sticky filter bar stays exactly one row tall regardless
 * of language, so the page below doesn't bounce when the bar mounts.
 *
 * Two improvements over the previous "scroll-row + hidden scrollbar" version:
 *
 *   1. <b>Right-edge fade gradient</b> via <c>mask-image</c> reveals that there
 *      are chips off-screen. Without it, Georgian (where labels like
 *      "კანალიზაციის გაწმენდა" are ~2× English width) silently clipped the
 *      tail end of the row with no affordance — the bug the user flagged.
 *      The fade tracks the end of the viewport, not the content, so it stays
 *      crisp regardless of how many chips overflow.
 *
 *   2. <b>Vertical wheel pans horizontally</b> via a small wheel handler. On
 *      Windows mice the default vertical wheel does nothing inside a
 *      horizontal scroller; users had to drag with the cursor. Now spinning
 *      the wheel pans the chip row directly. macOS trackpads already supported
 *      horizontal scroll via two-finger swipe; this only changes the Windows
 *      mouse story.
 *
 * Uses the editorial <c>&lt;Chip&gt;</c> primitive so the active state matches the
 * rest of the redesign (inks in, everything else hairline).
 */
export function TradeFilter({ selected, onSelect, counts }: TradeFilterProps) {
  const { t } = useLanguage();
  const scrollerRef = useRef<HTMLDivElement | null>(null);

  // Convert vertical wheel deltas into horizontal scroll. Has to be a
  // non-passive listener attached via addEventListener — React's onWheel
  // is passive by default, and preventDefault on a passive listener is a
  // no-op (logs a console warning). Without preventDefault, the page also
  // scrolls vertically while the cursor is over the chip row, which feels
  // jittery. Only intercepts when the row actually has horizontal overflow,
  // so on wide screens (English, where everything fits) the page still
  // scrolls vertically as the user expects.
  useEffect(() => {
    const el = scrollerRef.current;
    if (!el) return;
    const onWheel = (e: WheelEvent) => {
      if (e.deltaY === 0) return;
      const overflows = el.scrollWidth > el.clientWidth + 1;
      if (!overflows) return;
      e.preventDefault();
      el.scrollLeft += e.deltaY;
    };
    el.addEventListener('wheel', onWheel, { passive: false });
    return () => el.removeEventListener('wheel', onWheel);
  }, []);

  return (
    <div
      ref={scrollerRef}
      className="scroll-row flex gap-2 overflow-x-auto pb-2"
      style={{
        // Fade the right edge so "there's more content" is visible at a glance.
        // The mask is in CSS-pixel space, so it stays put as chips scroll past
        // it — that's the desired affordance, not a bug.
        WebkitMaskImage:
          'linear-gradient(to right, black calc(100% - 32px), transparent 100%)',
        maskImage:
          'linear-gradient(to right, black calc(100% - 32px), transparent 100%)',
      }}
    >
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
