'use client';

import { useEffect, useState } from 'react';
import { BookingDto, BookingStatus, TradeType } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { formatDateTime, timeAgo, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { AddressMap } from '@/components/ui/AddressMap';
import { ChevronDown, Phone, MapPin, Calendar } from 'lucide-react';

/* ─────────────────────────────────────────────────────────────────────────
   Trade tint map — same palette as JobRequestRow for visual consistency.
   ───────────────────────────────────────────────────────────────────────── */
const TRADE_TINTS: Record<number, string> = {
  [TradeType.Plumber]: '#B45E3A',
  [TradeType.Electrician]: '#C89838',
  [TradeType.Carpenter]: '#8B5A3C',
  [TradeType.DrainCleaning]: '#4C6B7B',
  [TradeType.Handyman]: '#6B6354',
  [TradeType.HVAC]: '#5B7B8C',
  [TradeType.Finisher]: '#A8553E',
};

/* ─────────────────────────────────────────────────────────────────────────
   Colored status pill — matches JobRequestRow's editorial pill.
   ───────────────────────────────────────────────────────────────────────── */
const STATUS_GREEN = '#2FB673';
const STATUS_RED = '#D34A38';
const STATUS_AMBER = '#C89838';

function bookingStatusColor(status: BookingStatus): string {
  switch (status) {
    case BookingStatus.Pending: return STATUS_AMBER;
    case BookingStatus.Accepted: return STATUS_GREEN;
    case BookingStatus.Completed: return STATUS_GREEN;
    case BookingStatus.Rejected: return STATUS_RED;
    case BookingStatus.Cancelled: return STATUS_RED;
    default: return 'var(--muted)';
  }
}

function ColoredStatusPill({ label, color }: { label: string; color: string }) {
  return (
    <span
      className="inline-flex items-center font-mono uppercase whitespace-nowrap"
      style={{
        padding: '3px 9px',
        borderRadius: 5,
        border: `1px solid ${color}`,
        color,
        fontSize: 9,
        letterSpacing: '0.08em',
        fontWeight: 600,
      }}
    >
      {label}
    </span>
  );
}

/* ─────────────────────────────────────────────────────────────────────────
   ActionBtn — accept = filled accent, reject = outlined red, hover-invert.
   ───────────────────────────────────────────────────────────────────────── */
function ActionBtn({
  variant,
  onClick,
  children,
}: {
  variant: 'accept' | 'reject';
  onClick: (e: React.MouseEvent) => void;
  children: React.ReactNode;
}) {
  const styles =
    variant === 'accept'
      ? { bg: 'var(--accent)', color: '#fff', border: 'var(--accent)' }
      : { bg: 'transparent', color: STATUS_RED, border: STATUS_RED };

  return (
    <button
      onClick={onClick}
      style={{
        padding: '8px 14px',
        borderRadius: 8,
        border: `1px solid ${styles.border}`,
        background: styles.bg,
        color: styles.color,
        fontSize: 12,
        fontFamily: 'inherit',
        cursor: 'pointer',
        fontWeight: 600,
        letterSpacing: '-0.005em',
        transition: 'all 0.2s',
        whiteSpace: 'nowrap',
      }}
      onMouseEnter={(e) => {
        if (variant === 'accept') {
          (e.currentTarget as HTMLButtonElement).style.opacity = '0.9';
        } else {
          (e.currentTarget as HTMLButtonElement).style.background = styles.color;
          (e.currentTarget as HTMLButtonElement).style.color = '#fff';
        }
      }}
      onMouseLeave={(e) => {
        if (variant === 'accept') {
          (e.currentTarget as HTMLButtonElement).style.opacity = '1';
        } else {
          (e.currentTarget as HTMLButtonElement).style.background = styles.bg;
          (e.currentTarget as HTMLButtonElement).style.color = styles.color;
        }
      }}
    >
      {children}
    </button>
  );
}

/* ─────────────────────────────────────────────────────────────────────────
   BookingRow — editorial 3-column grid matching JobRequestRow design.
   ───────────────────────────────────────────────────────────────────────── */
interface BookingRowProps {
  booking: BookingDto;
  isCustomer: boolean;
  highlighted?: boolean;
  onStatusUpdate?: (id: string, status: BookingStatus) => void;
  /** Coin cost shown on the accept button (craftsman view). */
  acceptCost?: number;
}

export function BookingRow({ booking, isCustomer, highlighted = false, onStatusUpdate, acceptCost = 0 }: BookingRowProps) {
  const [expanded, setExpanded] = useState(highlighted);
  const [hover, setHover] = useState(false);
  const [enlargedImage, setEnlargedImage] = useState<string | null>(null);
  const { t, locale } = useLanguage();

  useEffect(() => {
    if (highlighted) setExpanded(true);
  }, [highlighted]);

  const otherPartyName = isCustomer ? booking.craftsmanName : booking.customerName;
  const otherPartyPhone = isCustomer ? booking.craftsmanPhone : booking.customerPhone;
  const otherPartyWhatsApp = isCustomer ? booking.craftsmanWhatsApp : booking.customerWhatsApp;

  const photos = booking.imageUrls ?? [];
  const hasPhoto = photos.length > 0;
  const tint = TRADE_TINTS[booking.tradeType] ?? '#6B6354';
  const isPending = booking.status === BookingStatus.Pending;

  const hasExpandContent =
    !!booking.description ||
    hasPhoto ||
    !!booking.address;

  const toggleExpand = () => {
    if (hasExpandContent) setExpanded((prev) => !prev);
  };

  // Status label + color
  const statusKey = ['pending', 'accepted', 'rejected', 'completed', 'cancelled'][booking.status - 1] || 'pending';
  const statusLabel = t(`statuses.${statusKey}`);
  const statusColor = bookingStatusColor(booking.status);

  return (
    <>
      <article
        id={`booking-${booking.id}`}
        onClick={toggleExpand}
        onMouseEnter={() => setHover(true)}
        onMouseLeave={() => setHover(false)}
        className="transition-all duration-300 overflow-hidden dash-job-row"
        style={{
          display: 'grid',
          gridTemplateColumns: '160px minmax(0, 1fr) 230px',
          borderRadius: 16,
          cursor: hasExpandContent ? 'pointer' : 'default',
          border: highlighted ? '1.5px solid var(--accent)' : '1px solid var(--line-soft)',
          background: hover ? 'var(--paper-warm)' : 'transparent',
          boxShadow: highlighted ? '0 0 0 3px rgba(245,158,11,0.18)' : undefined,
        }}
      >
        {/* ── Photo panel ─────────────────────────────────────────────── */}
        <div
          className="relative overflow-hidden"
          style={{ background: `${tint}33`, minHeight: 132 }}
        >
          {hasPhoto ? (
            // eslint-disable-next-line @next/next/no-img-element
            <img
              src={imageUrl(photos[0])}
              alt={booking.description}
              loading="lazy"
              className="absolute inset-0 w-full h-full object-cover"
              style={{
                transform: hover ? 'scale(1.05)' : 'scale(1)',
                transition: 'transform 0.6s cubic-bezier(.2,.6,.2,1)',
              }}
              onError={(e) => {
                (e.target as HTMLImageElement).style.display = 'none';
              }}
            />
          ) : (
            <div
              className="absolute inset-0 flex items-center justify-center"
              style={{
                background: `repeating-linear-gradient(135deg, rgba(255,255,255,0.05) 0 2px, transparent 2px 10px), linear-gradient(155deg, ${tint}E6, ${tint}99)`,
                color: 'rgba(255,255,255,0.85)',
              }}
            >
              <TradeIcon trade={booking.tradeType} size="lg" />
            </div>
          )}
          {photos.length > 1 && (
            <div
              className="absolute font-mono flex items-center gap-1.5"
              style={{
                bottom: 10,
                left: 10,
                padding: '3px 9px',
                borderRadius: 999,
                background: 'rgba(14,14,14,0.7)',
                color: '#fff',
                fontSize: 10,
                letterSpacing: '0.06em',
                backdropFilter: 'blur(8px)',
              }}
            >
              <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                <rect x="3" y="3" width="18" height="18" rx="2" />
                <circle cx="9" cy="9" r="2" />
                <path d="M21 15l-5-5L5 21" />
              </svg>
              {photos.length}
            </div>
          )}
        </div>

        {/* ── Main content ────────────────────────────────────────────── */}
        <div className="flex flex-col justify-center min-w-0" style={{ padding: '20px 26px' }}>
          {/* meta row */}
          <div className="flex items-center" style={{ gap: 10, marginBottom: 8 }}>
            <div
              className="inline-flex items-center justify-center shrink-0"
              style={{
                width: 26,
                height: 26,
                borderRadius: 8,
                background: 'var(--accent-soft)',
                color: 'var(--accent)',
              }}
            >
              <TradeIcon trade={booking.tradeType} size="sm" />
            </div>
            <span
              className="font-mono uppercase"
              style={{ fontSize: 10, letterSpacing: '0.08em', opacity: 0.55 }}
            >
              {t(`trades.${TRADE_KEYS[booking.tradeType]}`)}
            </span>
            <ColoredStatusPill label={statusLabel} color={statusColor} />
            <span
              className="font-mono"
              style={{ fontSize: 10, opacity: 0.4, marginLeft: 'auto', whiteSpace: 'nowrap' }}
            >
              {timeAgo(booking.createdAt, locale)}
            </span>
          </div>

          {/* title — other party name */}
          <h3
            className="serif"
            style={{
              margin: 0,
              fontSize: hover ? 25 : 22,
              lineHeight: 1.15,
              letterSpacing: '-0.02em',
              fontWeight: 400,
              color: hover ? 'var(--accent)' : 'var(--ink)',
              fontStyle: hover ? 'italic' : 'normal',
              transition: 'all 0.35s cubic-bezier(.2,.6,.2,1)',
              overflow: 'hidden',
              textOverflow: 'ellipsis',
              whiteSpace: 'nowrap',
            }}
          >
            {otherPartyName}
          </h3>

          {/* sub-meta row */}
          <div
            className="flex flex-wrap items-center"
            style={{ gap: 12, marginTop: 8, fontSize: 12, opacity: 0.65 }}
          >
            {booking.description && (
              <span
                style={{
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  whiteSpace: 'nowrap',
                  maxWidth: 260,
                }}
              >
                {booking.description}
              </span>
            )}
            <span className="inline-flex items-center gap-1">
              <Calendar className="w-3 h-3" />
              {formatDateTime(booking.preferredDate)}
            </span>
            {booking.address && (
              <span className="inline-flex items-center gap-1">
                <MapPin className="w-3 h-3" />
                <span style={{ maxWidth: 180, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                  {booking.address}
                </span>
              </span>
            )}
          </div>
        </div>

        {/* ── Right rail ──────────────────────────────────────────────── */}
        <div
          className="dash-job-rail flex flex-col items-end justify-center"
          style={{
            padding: '18px 22px',
            gap: 12,
            borderLeft: '1px dashed var(--line-soft)',
          }}
        >
          {/* Contact links */}
          {otherPartyPhone && (
            <a
              href={`tel:${otherPartyPhone}`}
              className="inline-flex items-center gap-1.5 hover:opacity-80 transition-opacity"
              style={{ fontSize: 13, color: 'var(--accent)', fontWeight: 500 }}
              onClick={(e) => e.stopPropagation()}
            >
              <Phone className="w-3.5 h-3.5" />
              {otherPartyPhone}
            </a>
          )}
          {otherPartyWhatsApp && (
            <a
              href={otherPartyWhatsApp}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-medium hover:opacity-80 transition-opacity"
              style={{ background: '#dcfce7', color: '#16a34a', fontSize: 11 }}
              onClick={(e) => e.stopPropagation()}
            >
              WhatsApp
            </a>
          )}

          {/* Action buttons for craftsman on pending bookings */}
          {!isCustomer && isPending && onStatusUpdate && (
            <div className="flex items-center gap-2">
              <ActionBtn
                variant="accept"
                onClick={(e) => {
                  e.stopPropagation();
                  onStatusUpdate(booking.id, BookingStatus.Accepted);
                }}
              >
                {t('dashboard.acceptBooking')}{acceptCost > 0 ? ` (${acceptCost} \u{1FA99})` : ''}
              </ActionBtn>
              <ActionBtn
                variant="reject"
                onClick={(e) => {
                  e.stopPropagation();
                  onStatusUpdate(booking.id, BookingStatus.Rejected);
                }}
              >
                {t('dashboard.rejectBooking')}
              </ActionBtn>
            </div>
          )}

          {/* Expand chevron */}
          {hasExpandContent && (
            <ChevronDown
              className="w-4 h-4"
              style={{
                opacity: 0.35,
                transform: expanded ? 'rotate(180deg)' : 'rotate(0)',
                transition: 'transform 0.3s',
              }}
            />
          )}
        </div>

        {/* ── Expand panel ────────────────────────────────────────────── */}
        {expanded && hasExpandContent && (
          <div
            style={{
              gridColumn: '1 / -1',
              borderTop: '1px dashed var(--line-soft)',
              padding: '22px 28px',
              background: 'var(--paper)',
              display: 'flex',
              flexDirection: 'column',
              gap: 16,
            }}
          >
            {/* Full description */}
            {booking.description && (
              <p className="ugc-text" style={{ fontSize: 14, lineHeight: 1.65, opacity: 0.75, margin: 0 }}>
                {booking.description}
              </p>
            )}

            {/* Contact phone (additional) */}
            {booking.contactPhone && booking.contactPhone !== otherPartyPhone && (
              <p className="flex items-center gap-1.5" style={{ fontSize: 13, opacity: 0.65, margin: 0 }}>
                <Phone className="w-3.5 h-3.5" />
                {booking.contactPhone}
                <span style={{ fontSize: 11, opacity: 0.6 }}>({t('dashboard.contactPhone')})</span>
              </p>
            )}

            {/* Address + map */}
            {booking.address && (
              <div className="flex flex-col gap-2">
                <p className="flex items-start gap-1.5 min-w-0" style={{ fontSize: 13, opacity: 0.65, margin: 0 }}>
                  <MapPin className="w-3.5 h-3.5 shrink-0 mt-0.5" /> <span className="ugc-text">{booking.address}</span>
                </p>
                <AddressMap address={booking.address} />
              </div>
            )}

            {/* Photos grid */}
            {hasPhoto && (
              <div>
                <p className="font-mono uppercase" style={{ fontSize: 9, letterSpacing: '0.1em', opacity: 0.4, marginBottom: 8 }}>
                  {t('common.photos')}
                </p>
                <div className="flex flex-wrap gap-2">
                  {photos.map((url, i) => (
                    // eslint-disable-next-line @next/next/no-img-element
                    <img
                      key={i}
                      src={imageUrl(url)}
                      alt={`booking-photo-${i}`}
                      className="object-cover cursor-pointer hover:opacity-80 transition-opacity"
                      style={{ width: 96, height: 96, borderRadius: 10, border: '1px solid var(--line-soft)' }}
                      onClick={(e) => {
                        e.stopPropagation();
                        setEnlargedImage(url);
                      }}
                    />
                  ))}
                </div>
              </div>
            )}
          </div>
        )}
      </article>

      {/* ── Enlarged image overlay ──────────────────────────────────── */}
      {enlargedImage && (
        <div
          className="fixed inset-0 bg-black/80 z-50 flex items-center justify-center p-4"
          onClick={() => setEnlargedImage(null)}
        >
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img
            src={imageUrl(enlargedImage)}
            alt="enlarged"
            className="max-w-full max-h-[90vh] rounded-xl object-contain"
          />
        </div>
      )}
    </>
  );
}
