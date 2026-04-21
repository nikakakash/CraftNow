'use client';

import { useEffect, useState } from 'react';

interface TickerItem {
  text: string;
  time: string;
}

interface LiveTickerProps {
  /** Rotating list. One item shown at a time; advances every ~3.2s. */
  feed: TickerItem[];
}

/**
 * Single-line rotating ticker with a pulsing green dot. Used in the hero's
 * top-right to suggest a live platform without actually streaming real events.
 * The feed is static i18n copy — don't wire this to live notifications (they'd
 * be noisy and flicker constantly).
 */
export function LiveTicker({ feed }: LiveTickerProps) {
  const [idx, setIdx] = useState(0);

  useEffect(() => {
    if (feed.length < 2) return;
    const t = setInterval(() => setIdx((i) => (i + 1) % feed.length), 3200);
    return () => clearInterval(t);
  }, [feed.length]);

  if (feed.length === 0) return null;
  const item = feed[idx];

  return (
    <div className="flex items-center gap-2.5 overflow-hidden h-5">
      <span
        className="pulse w-[7px] h-[7px] rounded-full flex-shrink-0"
        style={{ background: '#2FB673' }}
      />
      <div className="overflow-hidden h-5 flex-1">
        <div
          key={idx}
          className="text-xs tracking-[-0.005em]"
          style={{ animation: 'fadeSlide 0.5s cubic-bezier(.2,.6,.2,1)' }}
        >
          <span>{item.text}</span>
          <span className="font-mono ml-2.5 opacity-50 text-[10px]">{item.time}</span>
        </div>
      </div>
    </div>
  );
}
