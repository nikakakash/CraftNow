'use client';

import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

interface ChipProps {
  active?: boolean;
  onClick?: () => void;
  children: ReactNode;
  className?: string;
}

/**
 * Filter pill. Hairline border when inactive; inverts to ink bg with paper
 * text when active. Used for trade filters on the browse page and for the
 * Grid/List/Map view toggle.
 */
export function Chip({ active = false, onClick, children, className }: ChipProps) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        'inline-flex items-center gap-2 whitespace-nowrap cursor-pointer font-inherit transition-colors',
        'px-3.5 py-2 rounded-full text-[13px]',
        active
          ? 'border-[1.5px]'
          : 'border-[1.5px]',
        className,
      )}
      style={{
        background: active ? 'var(--ink)' : 'transparent',
        color: active ? 'var(--paper)' : 'var(--ink)',
        borderColor: active ? 'var(--ink)' : 'var(--line-soft)',
      }}
    >
      {children}
    </button>
  );
}
