'use client';

import type { CSSProperties, ReactNode } from 'react';
import { cn } from '@/lib/utils';

interface KickerProps {
  children: ReactNode;
  className?: string;
  style?: CSSProperties;
}

/**
 * Tiny uppercase mono label — opens every section per the reference. Typical use:
 * <Kicker>01 — Services</Kicker> or <Kicker>Tbilisi · Est. 2024</Kicker>.
 * Inherits color; pair with an accent wrapper to tint when needed.
 */
export function Kicker({ children, className, style }: KickerProps) {
  return (
    <div
      className={cn(
        'font-mono text-[11px] uppercase tracking-[0.12em] opacity-55 font-medium',
        className,
      )}
      style={style}
    >
      {children}
    </div>
  );
}
