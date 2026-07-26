'use client';

import { type FormEvent, useState } from 'react';
import { cn } from '@/lib/utils';

interface SearchInputProps {
  placeholder?: string;
  /** Accessible name for the field — placeholders alone aren't a label. */
  label?: string;
  /** Accessible name for the submit button (defaults to English "Search"). */
  submitLabel?: string;
  size?: 'sm' | 'lg';
  defaultValue?: string;
  /** Invoked on form submit (Enter or arrow-click). */
  onSubmit?: (value: string) => void;
  className?: string;
}

/**
 * Pill-shaped search input with a submit arrow button sitting inside the
 * hairline frame. Used in the homepage hero. Text input stays transparent —
 * the ink-bordered pill is the visual anchor.
 */
export function SearchInput({
  placeholder, label, submitLabel = 'Search', size = 'lg', defaultValue = '', onSubmit, className,
}: SearchInputProps) {
  const [value, setValue] = useState(defaultValue);

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    onSubmit?.(value.trim());
  };

  return (
    <form
      onSubmit={handleSubmit}
      className={cn(
        'flex items-center gap-2.5 w-full max-w-[560px] mx-auto',
        className,
      )}
      style={{
        background: 'var(--paper)',
        border: '1.5px solid var(--ink)',
        borderRadius: 999,
        padding: size === 'lg' ? '6px 6px 6px 22px' : '4px 4px 4px 16px',
      }}
    >
      <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden>
        <circle cx="11" cy="11" r="7" />
        <path d="M21 21l-4.3-4.3" />
      </svg>
      <input
        type="text"
        value={value}
        onChange={(e) => setValue(e.target.value)}
        placeholder={placeholder}
        aria-label={label ?? placeholder}
        // M21: cap input to 100 chars so a pasted blob can't be submitted to
        // the search API. Nothing on the backend needs more than a short phrase.
        maxLength={100}
        className="flex-1 border-none outline-none bg-transparent font-inherit"
        style={{
          color: 'var(--ink)',
          fontSize: size === 'lg' ? 15 : 13,
          padding: size === 'lg' ? '12px 0' : '8px 0',
        }}
      />
      <button
        type="submit"
        className="btn btn-primary"
        style={{
          padding: size === 'lg' ? '12px 22px' : '8px 16px',
          fontSize: size === 'lg' ? 14 : 12,
        }}
        aria-label={submitLabel}
      >
        →
      </button>
    </form>
  );
}
