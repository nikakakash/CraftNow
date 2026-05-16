'use client';

import Link from 'next/link';
import type { CraftsmanProfile } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { getInitials, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { Photo } from './Photo';
import { Stars } from './Stars';

interface ProRowProps {
  craftsman: CraftsmanProfile;
}

/**
 * List-view row. Hairline-bordered, grid-layout, hover-tinted. Omits columns
 * we don't have data for (hourly rate, response time) per redesign decision #2.
 * On narrow screens the right-most column stacks below.
 */
export function ProRow({ craftsman }: ProRowProps) {
  const { t } = useLanguage();
  const primaryTrade = craftsman.trades[0];
  const tradeLabel = primaryTrade != null ? t(`trades.${TRADE_KEYS[primaryTrade]}`) : '';
  // Only show the rate column when the craftsman actually set one — we never
  // fabricate a default, per the redesign's "real data only" rule.
  const hasRate = craftsman.hourlyRate != null && craftsman.hourlyRate > 0;

  return (
    <Link
      href={`/craftsmen/${craftsman.id}`}
      className="block py-5 border-t hover:bg-[rgba(14,14,14,0.025)] dark:hover:bg-[rgba(244,239,230,0.03)] transition-colors"
      style={{ borderColor: 'var(--line-soft)' }}
    >
      {/* Flex (not grid) so the rate reliably pins to the far right edge
          regardless of whether the portfolio column is rendered. `items-center`
          vertically aligns the rate with the middle of the identity block —
          visually landing in line with the craftsman's name. */}
      <div className="flex items-center gap-4 md:gap-6">
        <div className="w-[90px] md:w-[110px] flex-shrink-0">
          {craftsman.profilePhotoUrl ? (
            <Photo
              label={craftsman.fullName}
              aspect="1/1"
              src={imageUrl(craftsman.profilePhotoUrl)}
              className="rounded-[10px]"
              style={{ width: '100%' }}
            />
          ) : (
            /* Initials fallback — same visual language as the navbar avatar.
               Previously this slot rendered the Photo component's dev-style
               striped "IMG · NAME" placeholder, which looked unfinished for
               real craftsmen without a photo uploaded. */
            <div
              className="rounded-[10px] flex items-center justify-center font-semibold select-none"
              style={{
                aspectRatio: '1 / 1',
                width: '100%',
                background: 'var(--accent)',
                color: '#fff',
                fontSize: 'clamp(20px, 3vw, 28px)',
                letterSpacing: '-0.01em',
              }}
              // L10 a11y: avatar equivalent of the <img> branch — mark as img
              // so screen readers treat it consistently.
              role="img"
              aria-label={craftsman.fullName}
            >
              {getInitials(craftsman.fullName)}
            </div>
          )}
        </div>

        <div className="flex-1 min-w-0">
          <div className="flex items-center gap-2 mb-1.5">
            <h3
              className="serif font-normal m-0"
              style={{ fontSize: 'clamp(20px, 5vw, 26px)', lineHeight: 1.1, letterSpacing: '-0.01em' }}
            >
              {craftsman.fullName}
            </h3>
            {craftsman.isVerified && (
              <svg width="14" height="14" viewBox="0 0 24 24" fill="var(--accent)" aria-hidden>
                <path d="M12 2l2.4 4.8 5.3.8-3.8 3.7.9 5.3L12 14l-4.8 2.5.9-5.3L4.3 7.6l5.3-.8L12 2z" />
              </svg>
            )}
            {craftsman.isAvailable && (
              <span className="pulse w-[7px] h-[7px] rounded-full" style={{ background: '#2FB673' }} />
            )}
          </div>
          <div className="text-[13px] opacity-70 mb-2.5">
            {tradeLabel}
            {tradeLabel && craftsman.city && ' · '}
            {craftsman.city}
          </div>
          <div className="flex items-center gap-2 text-xs">
            <Stars rating={craftsman.averageRating} size={11} />
            <span className="font-semibold">{craftsman.averageRating.toFixed(2)}</span>
            <span className="opacity-50">({craftsman.reviewCount})</span>
          </div>
        </div>

        {/* Portfolio count — a "work history" proxy. Tucked between identity
            and rate on wider screens, hidden on narrow to leave room for the
            more important rate column. */}
        {craftsman.portfolioUrls.length > 0 && (
          <div className="hidden md:block flex-shrink-0 text-right">
            <div className="font-mono text-[10px] uppercase tracking-[0.06em] opacity-55 mb-1">
              {t('settings.portfolio')}
            </div>
            <div
              className="serif"
              style={{ fontSize: 28, lineHeight: 1, fontWeight: 400 }}
            >
              {craftsman.portfolioUrls.length}
            </div>
          </div>
        )}

        {/* Rate — far right, visible at all viewport widths so the price is
            always readable next to the name. Serif price + mono "/hr" subtitle. */}
        {hasRate && (
          <div className="flex-shrink-0 text-right whitespace-nowrap">
            <div
              className="serif"
              style={{ fontSize: 28, lineHeight: 1, fontWeight: 400 }}
            >
              ₾{Number(craftsman.hourlyRate)}
            </div>
            <div className="font-mono text-[10px] uppercase tracking-[0.06em] opacity-55 mt-1">
              {t('craftsmen.perHour') || '/hr'}
            </div>
          </div>
        )}
      </div>
    </Link>
  );
}
