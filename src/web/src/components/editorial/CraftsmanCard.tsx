'use client';

import Link from 'next/link';
import type { CraftsmanProfile } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { getInitials, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { Photo } from './Photo';
import { Stars } from './Stars';

interface CraftsmanCardProps {
  craftsman: CraftsmanProfile;
  /** Optional scroll-snap style for horizontal rows; omit for grids. */
  scrollSnap?: boolean;
}

/**
 * Portrait-oriented craftsman card used on the homepage featured row and
 * the browse grid. Real data only — fields not in <see cref="CraftsmanProfile"/>
 * (e.g. hourly rate, district, years active) are deliberately omitted per the
 * redesign's decision #2, rather than faked.
 *
 * Previously named <c>CraftsmanCardCn</c> during the editorial-folder
 * transition; renamed to <c>CraftsmanCard</c> (L1) once the folder rename
 * settled. The legacy pre-redesign card lives at
 * <c>src/components/craftsmen/CraftsmanCard.tsx</c> and is still used by
 * /favorites (which needs its heart-toggle UI); keeping both is intentional
 * until /favorites is redesigned.
 */
export function CraftsmanCard({ craftsman, scrollSnap = false }: CraftsmanCardProps) {
  const { t } = useLanguage();
  const primaryTrade = craftsman.trades[0];
  const tradeLabel = primaryTrade != null ? t(`trades.${TRADE_KEYS[primaryTrade]}`) : '';

  return (
    <Link
      href={`/craftsmen/${craftsman.id}`}
      className="block cursor-pointer"
      style={scrollSnap ? { flex: '0 0 min(320px, calc(100vw - 56px))', scrollSnapAlign: 'start' } : undefined}
    >
      <div className="relative mb-4">
        {craftsman.profilePhotoUrl ? (
          <Photo
            label={craftsman.fullName}
            aspect="4/5"
            src={imageUrl(craftsman.profilePhotoUrl)}
            className="rounded-[14px]"
          />
        ) : (
          /* Initials fallback — same pattern as the navbar avatar + ProRow.
             Looks finished (unlike the striped dev placeholder) for craftsmen
             who haven't uploaded a photo yet. */
          <div
            className="rounded-[14px] flex items-center justify-center font-semibold select-none"
            style={{
              aspectRatio: '4 / 5',
              width: '100%',
              background: 'var(--accent)',
              color: '#fff',
              fontSize: 'clamp(32px, 4vw, 56px)',
              letterSpacing: '-0.02em',
            }}
            // L10 a11y: it's semantically an avatar image; announce accordingly
            // so screen readers treat this like the <img> branch above.
            role="img"
            aria-label={craftsman.fullName}
          >
            {getInitials(craftsman.fullName)}
          </div>
        )}

        {/* Badges top-left — verified + available. Only render if true. */}
        <div className="absolute top-3 left-3 flex gap-1.5 flex-wrap">
          {craftsman.isVerified && (
            <span
              className="inline-flex items-center gap-1 rounded-full text-[10px] font-semibold px-2.5 py-1"
              style={{ background: 'rgba(255,255,255,0.95)', color: 'var(--ink)' }}
            >
              <svg width="10" height="10" viewBox="0 0 24 24" fill="var(--accent)" aria-hidden>
                <path d="M12 2l2.4 4.8 5.3.8-3.8 3.7.9 5.3L12 14l-4.8 2.5.9-5.3L4.3 7.6l5.3-.8L12 2z" />
              </svg>
              {t('statuses.verified')}
            </span>
          )}
          {craftsman.isAvailable && (
            <span
              className="inline-flex items-center gap-1.5 rounded-full text-[10px] font-semibold px-2.5 py-1 text-white"
              style={{ background: 'rgba(47, 182, 115, 0.95)' }}
            >
              <span className="w-[5px] h-[5px] rounded-full bg-white" />
              {t('craftsmen.availableBadge')}
            </span>
          )}
        </div>
      </div>

      <div className="flex items-start justify-between gap-2.5">
        <div className="min-w-0 flex-1">
          <h3
            className="serif font-normal m-0 mb-1"
            style={{ fontSize: 24, lineHeight: 1.1, letterSpacing: '-0.01em' }}
          >
            {craftsman.fullName}
          </h3>
          {(tradeLabel || craftsman.city) && (
            <div className="text-[13px] opacity-65 mb-2.5">
              {tradeLabel}
              {tradeLabel && craftsman.city && ' · '}
              {craftsman.city}
            </div>
          )}
          <div className="flex items-center gap-2 text-[13px]">
            <Stars rating={craftsman.averageRating} size={12} />
            <span className="font-semibold">{craftsman.averageRating.toFixed(2)}</span>
            <span className="opacity-50">({craftsman.reviewCount})</span>
          </div>
        </div>
      </div>
    </Link>
  );
}
