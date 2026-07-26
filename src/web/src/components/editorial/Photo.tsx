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
            // If the image fails to load, hide it and paint the striped
            // placeholder onto the frame so a broken URL never leaves an empty
            // or half-transparent box (see audit finding #4). We set the stripe
            // background on the parent because, when a `src` is present, the
            // frame only carries a faint 25%-opacity tint.
            const img = e.currentTarget as HTMLImageElement;
            img.style.display = 'none';
            const frame = img.parentElement;
            if (frame) {
              const base = tint ?? '#8a7f6f';
              frame.style.background =
                `repeating-linear-gradient(135deg, rgba(255,255,255,0.05) 0 2px, transparent 2px 10px), ` +
                `linear-gradient(155deg, ${base}E6 0%, ${base}99 100%)`;
            }
          }}
        />
      )}
      {children}
      {label && !src && <div className="label">IMG · {label}</div>}
    </div>
  );
}
