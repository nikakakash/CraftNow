'use client';

import type { CSSProperties, ReactNode } from 'react';
import { cn } from '@/lib/utils';

interface PhotoProps {
  /** Dev-time label, rendered in the bottom corner when no src is provided. */
  label?: string;
  /** CSS aspect-ratio value (e.g. "4/5", "1/1", "16/11"). Defaults to "4/5". */
  aspect?: string;
  /** Image URL. Omit to render the striped placeholder. */
  src?: string;
  /** Tinted background shown while the image loads (or always if no src). */
  tint?: string;
  /** Swap to dark-variant stripe pattern for use over dark backgrounds. */
  dark?: boolean;
  className?: string;
  style?: CSSProperties;
  children?: ReactNode;
}

/**
 * Frame for photography. When src is provided, renders an object-cover image
 * with a subtle hover zoom (via sibling .photo-ph:hover img in globals.css
 * or inline transition). When src is absent, falls back to a striped warm-paper
 * field with a tiny mono label — the "IMG · description" aesthetic from the
 * reference prototype, useful during development.
 */
export function Photo({
  label, aspect = '4/5', src, tint, dark = false, className, style, children,
}: PhotoProps) {
  // When a tint is passed and there's no src, paint the stripe pattern over a
  // tinted gradient. When src is present, tint becomes a subtle load-time color.
  const tintBackground = tint && !src
    ? `repeating-linear-gradient(135deg, rgba(255,255,255,0.05) 0 2px, transparent 2px 10px), linear-gradient(155deg, ${tint}E6 0%, ${tint}99 100%)`
    : undefined;

  return (
    <div
      className={cn('photo-ph', dark && 'dark', className)}
      style={{
        aspectRatio: aspect,
        borderRadius: 0,
        overflow: 'hidden',
        position: 'relative',
        ...(tintBackground ? { background: tintBackground } : {}),
        ...(src && tint ? { background: `${tint}40` } : {}),
        ...style,
      }}
    >
      {src && (
        /* eslint-disable-next-line @next/next/no-img-element */
        <img
          src={src}
          alt={label ?? ''}
          loading="lazy"
          decoding="async"
          className="absolute inset-0 w-full h-full object-cover transition-transform duration-500 ease-[cubic-bezier(.2,.6,.2,1)] hover:scale-[1.03]"
          onError={(e) => {
            // If the CDN image 404s, hide it — the striped fallback shows through.
            (e.currentTarget as HTMLImageElement).style.display = 'none';
          }}
        />
      )}
      {children}
      {label && !src && <div className="label">IMG · {label}</div>}
    </div>
  );
}
