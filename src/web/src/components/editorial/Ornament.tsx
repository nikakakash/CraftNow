'use client';

import { cn } from '@/lib/utils';

interface OrnamentProps {
  className?: string;
}

/**
 * Georgian-inspired section divider: two thin horizontal rules with a ringed
 * dot in the middle. Used between editorial sections. Uses `currentColor` so
 * the ambient text color flows through — wrap in a tinted div to accent.
 */
export function Ornament({ className }: OrnamentProps) {
  return (
    <svg
      viewBox="0 0 80 16"
      width="80"
      height="16"
      className={cn(className)}
      style={{ color: 'currentColor' }}
      aria-hidden
    >
      <path d="M0 8 L30 8 M50 8 L80 8" stroke="currentColor" strokeWidth="1" fill="none" />
      <circle cx="40" cy="8" r="3" fill="none" stroke="currentColor" strokeWidth="1" />
      <circle cx="40" cy="8" r="0.8" fill="currentColor" />
    </svg>
  );
}
