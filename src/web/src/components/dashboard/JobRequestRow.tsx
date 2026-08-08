'use client';

import { useEffect, useState } from 'react';
import { JobRequestDto, BidDto, BidStatus, JobRequestStatus, TradeType } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { formatGEL, formatDateTime, timeAgo, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { BidCard } from '@/components/jobs/BidCard';
import { AddressMap } from '@/components/ui/AddressMap';
import { ChevronDown, MapPin, Phone, Calendar } from 'lucide-react';

interface JobRequestRowProps {
  job: JobRequestDto;
  isOwner: boolean;
  /** When set, renders the craftsman-bid variant (price + offer accept/decline + revealed contact). */
  myBid?: BidDto;
  highlighted?: boolean;
  /** Client action: send an offer to a selected applicant. */
  onSendOffer?: (jobId: string, bidId: string) => void;
  /** Craftsman action: accept (charges coins) or decline a received offer. */
  onRespondOffer?: (jobId: string, bidId: string, accept: boolean) => void;
  onComplete?: (jobId: string) => void;
  onDelete?: (jobId: string) => void;
}

/* ─────────────────────────────────────────────────────────────────────────
   Same trade tint map used by the public Jobs page (cn/Jobs.jsx aesthetic).
   Local duplicate avoids spinning up a shared module for one constant.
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
   Colored status pill — mirrors the cn/Dashboard.jsx StatusPill. The shared
   StatusBadge is neutral by design; for the dashboard rows we want the same
   semantic color as the prototype (amber/accent/green/red), so this lives
   locally rather than overriding the shared component.
   ───────────────────────────────────────────────────────────────────────── */
const STATUS_GREEN = '#2FB673';
const STATUS_RED = '#D34A38';
const STATUS_AMBER = '#C89838';

function jobStatusColor(status: JobRequestStatus): string {
  switch (status) {
    case JobRequestStatus.Open: return STATUS_AMBER;
    case JobRequestStatus.InProgress: return 'var(--accent)';
    case JobRequestStatus.Completed: return STATUS_GREEN;
    case JobRequestStatus.Cancelled: return STATUS_RED;
    default: return 'var(--muted)';
  }
}

function bidStatusColor(status: BidStatus): string {
  switch (status) {
    case BidStatus.Pending: return STATUS_AMBER;
    case BidStatus.Offered: return 'var(--accent)';
    case BidStatus.Accepted: return STATUS_GREEN;
    case BidStatus.Rejected: return STATUS_RED;
    case BidStatus.Declined: return STATUS_RED;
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
   ActionBtn — port of cn/Dashboard.jsx ActionBtn. Accept = filled accent,
   reject = outlined red, with a hover-invert effect.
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

export function JobRequestRow({
  job,
  isOwner,
  myBid,
  highlighted = false,
  onSendOffer,
  onRespondOffer,
  onComplete,
  onDelete,
}: JobRequestRowProps) {
  const [expanded, setExpanded] = useState(highlighted);
  const [hover, setHover] = useState(false);
  const { t, locale } = useLanguage();

  // What accepting THIS job costs. Served per-job by the API (value-scaled by the client's
  // budget) — never a global flat number, which used to disagree with what was charged.
  const acceptCost = job.acceptCost ?? 0;

  useEffect(() => {
    if (highlighted) setExpanded(true);
  }, [highlighted]);

  const photos = job.imageUrls ?? [];
  const hasPhoto = photos.length > 0;
  const tint = TRADE_TINTS[job.tradeType] ?? '#6B6354';
  const isMyBidView = !!myBid;
  const hasOutstandingOffer = job.bids.some((b) => b.status === BidStatus.Offered);

  // Expand panel reveals full description, photos, address+map, and the
  // applicants list for owners. Hide the chevron when there's nothing extra.
  const hasExpandContent =
    !!job.description ||
    hasPhoto ||
    !!job.address ||
    (isOwner && job.bids.length > 0);

  const toggleExpand = () => {
    if (hasExpandContent) setExpanded((prev) => !prev);
  };

  // Resolve status label + color
  const statusLabel = isMyBidView
    ? t(['statuses.applied', 'statuses.accepted', 'statuses.rejected', 'statuses.offered', 'statuses.declined'][myBid!.status - 1] || 'statuses.applied')
    : t(['statuses.open', 'statuses.inProgress', 'statuses.completed', 'statuses.cancelled'][job.status - 1] || 'statuses.open');
  const statusColor = isMyBidView ? bidStatusColor(myBid!.status) : jobStatusColor(job.status);

  return (
    <article
      id={`job-${job.id}`}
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
            alt={job.description}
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
            <TradeIcon trade={job.tradeType} size="lg" />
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
            <TradeIcon trade={job.tradeType} size="sm" />
          </div>
          <span className="font-medium" style={{ fontSize: 13, color: 'var(--accent)' }}>
            {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
          </span>
          <ColoredStatusPill label={statusLabel} color={statusColor} />
          {job.subCategory && (
            <span style={{ fontSize: 11, opacity: 0.5 }}>· {job.subCategory}</span>
          )}
          <span
            className="font-mono whitespace-nowrap ml-auto"
            style={{ fontSize: 10, letterSpacing: '0.06em', opacity: 0.5 }}
          >
            {timeAgo(job.createdAt, locale)}
          </span>
          {hasExpandContent && (
            <ChevronDown
              className="shrink-0 transition-transform duration-200"
              style={{
                width: 14,
                height: 14,
                color: 'var(--muted)',
                opacity: 0.7,
                transform: expanded ? 'rotate(180deg)' : 'none',
              }}
            />
          )}
        </div>

        {/* title — editorial hover effect */}
        <h3
          className="serif"
          style={{
            fontSize: hover ? 25 : 22,
            lineHeight: 1.1,
            letterSpacing: '-0.02em',
            margin: 0,
            fontWeight: 400,
            fontStyle: hover ? 'italic' : 'normal',
            color: hover ? 'var(--accent)' : 'var(--ink)',
            transition: 'all 0.3s',
            overflow: 'hidden',
            textOverflow: 'ellipsis',
            whiteSpace: 'nowrap',
          }}
        >
          {/* In customer "my jobs" the description IS the title. In craftsman
              "my bids" the customer name reads better as the row title. */}
          {isMyBidView
            ? job.customerName || t(`trades.${TRADE_KEYS[job.tradeType]}`)
            : job.description}
        </h3>

        {/* sub-meta row */}
        <div
          className="flex items-center flex-wrap"
          style={{ gap: 12, marginTop: 10, fontSize: 12, opacity: 0.65 }}
        >
          {!isMyBidView && job.customerName && <span>{job.customerName}</span>}
          {!isMyBidView && job.customerName && (job.address || job.preferredDate) && (
            <span style={{ opacity: 0.4 }}>·</span>
          )}
          {job.address && (
            <span
              className="font-mono inline-flex items-center uppercase"
              style={{
                fontSize: 10,
                letterSpacing: '0.05em',
                gap: 4,
                maxWidth: 240,
                overflow: 'hidden',
                textOverflow: 'ellipsis',
                whiteSpace: 'nowrap',
              }}
            >
              <MapPin style={{ width: 11, height: 11 }} />
              {job.address}
            </span>
          )}
          {job.preferredDate && (
            <span className="inline-flex items-center" style={{ gap: 4 }}>
              <Calendar style={{ width: 11, height: 11 }} />
              {formatDateTime(job.preferredDate)}
            </span>
          )}
          {job.distanceKm != null && (
            <span style={{ color: STATUS_GREEN, fontWeight: 500 }}>
              {job.distanceKm.toFixed(1)} {t('jobs.kmAway')}
            </span>
          )}
        </div>

        {/* Revealed contact phone — only after the deal is sealed (craftsman view) */}
        {isMyBidView && job.isUnlocked && job.contactPhone && (
          <a
            href={`tel:${job.contactPhone}`}
            onClick={(e) => e.stopPropagation()}
            className="inline-flex items-center self-start"
            style={{
              marginTop: 10,
              gap: 6,
              fontSize: 14,
              fontWeight: 500,
              color: 'var(--accent)',
              textDecoration: 'none',
            }}
          >
            <Phone style={{ width: 14, height: 14 }} />
            {job.contactPhone}
          </a>
        )}
      </div>

      {/* ── Right rail ───────────────────────────────────────────────── */}
      <div
        onClick={(e) => {
          if (hasExpandContent) e.stopPropagation();
        }}
        className="flex flex-col justify-center items-end text-right dash-job-rail"
        style={{
          padding: '20px 24px',
          gap: 12,
          borderLeft: '1px dashed var(--line-soft)',
        }}
      >
        {/* Money headline */}
        {isMyBidView ? (
          <div>
            <div
              className="serif"
              style={{ fontSize: 28, lineHeight: 1, letterSpacing: '-0.02em', color: 'var(--accent)' }}
            >
              {formatGEL(myBid!.price)}
            </div>
            <div
              className="font-mono uppercase"
              style={{ fontSize: 9, letterSpacing: '0.08em', opacity: 0.5, marginTop: 4 }}
            >
              {t('bids.price')}
            </div>
            {job.budget != null && (
              <div style={{ fontSize: 10, opacity: 0.5, marginTop: 6 }}>
                {t('jobs.budget')}: {formatGEL(job.budget)}
              </div>
            )}
          </div>
        ) : job.budget != null ? (
          <div>
            <div className="serif" style={{ fontSize: 28, lineHeight: 1, letterSpacing: '-0.02em' }}>
              {formatGEL(job.budget)}
            </div>
            <div
              className="font-mono uppercase"
              style={{ fontSize: 9, letterSpacing: '0.08em', opacity: 0.5, marginTop: 4 }}
            >
              {t('jobs.budgetLabel')}
            </div>
          </div>
        ) : (
          <div style={{ fontSize: 12, fontStyle: 'italic', opacity: 0.5 }}>
            {t('jobs.noBudget')}
          </div>
        )}

        {/* Bid count — owner only */}
        {!isMyBidView && (
          <div
            style={{
              fontSize: 12,
              color: job.bidCount > 0 ? 'var(--accent)' : 'var(--muted)',
              fontWeight: job.bidCount > 0 ? 600 : 400,
            }}
          >
            {job.bidCount} {job.bidCount === 1 ? t('jobs.bidCount') : t('jobs.bidsCount')}
          </div>
        )}

        {/* Owner actions */}
        {isOwner && !isMyBidView && job.status === JobRequestStatus.InProgress && onComplete && (
          <ActionBtn
            variant="accept"
            onClick={(e) => {
              e.stopPropagation();
              onComplete(job.id);
            }}
          >
            {t('dashboard.completeJob')}
          </ActionBtn>
        )}
        {isOwner && !isMyBidView && job.status === JobRequestStatus.Open && onDelete && (
          <ActionBtn
            variant="reject"
            onClick={(e) => {
              e.stopPropagation();
              if (confirm(t('dashboard.confirmDelete'))) onDelete(job.id);
            }}
          >
            {t('dashboard.deleteJob')}
          </ActionBtn>
        )}

        {/* Craftsman: accept/decline a received offer */}
        {isMyBidView && myBid!.status === BidStatus.Offered && onRespondOffer && (
          <div className="flex flex-col items-end" style={{ gap: 8 }}>
            <p
              style={{
                fontSize: 10,
                opacity: 0.55,
                maxWidth: 180,
                margin: 0,
                lineHeight: 1.4,
                textAlign: 'right',
              }}
            >
              {t('offers.acceptHint').replace('{coins}', String(acceptCost))}
            </p>
            <div className="flex items-center" style={{ gap: 6 }}>
              <ActionBtn
                variant="accept"
                onClick={(e) => {
                  e.stopPropagation();
                  onRespondOffer(job.id, myBid!.id, true);
                }}
              >
                {t('offers.acceptCoins').replace('{coins}', String(acceptCost))}
              </ActionBtn>
              <ActionBtn
                variant="reject"
                onClick={(e) => {
                  e.stopPropagation();
                  onRespondOffer(job.id, myBid!.id, false);
                }}
              >
                {t('offers.decline')}
              </ActionBtn>
            </div>
          </div>
        )}

        {/* Bid proposed date — craftsman view */}
        {isMyBidView && myBid!.proposedDate && (
          <span
            className="inline-flex items-center"
            style={{ fontSize: 10, opacity: 0.5, gap: 4 }}
          >
            <Calendar style={{ width: 10, height: 10 }} />
            {formatDateTime(myBid!.proposedDate)}
          </span>
        )}
      </div>

      {/* ── Expand panel ─────────────────────────────────────────────── */}
      {expanded && hasExpandContent && (
        <div
          onClick={(e) => e.stopPropagation()}
          style={{
            gridColumn: '1 / -1',
            borderTop: '1px solid var(--line-soft)',
            background: 'var(--paper)',
            padding: '20px 26px',
            display: 'flex',
            flexDirection: 'column',
            gap: 16,
          }}
        >
          {/* Full description (no truncation) */}
          {job.description && (
            <p
              style={{
                fontSize: 14,
                lineHeight: 1.6,
                opacity: 0.8,
                margin: 0,
                whiteSpace: 'pre-wrap',
              }}
            >
              {job.description}
            </p>
          )}

          {/* Photos grid */}
          {hasPhoto && (
            <div>
              <div
                className="font-mono uppercase"
                style={{
                  fontSize: 10,
                  letterSpacing: '0.08em',
                  opacity: 0.55,
                  marginBottom: 10,
                }}
              >
                {t('common.photos')}
              </div>
              <div className="flex flex-wrap" style={{ gap: 8 }}>
                {photos.map((url, i) => (
                  // eslint-disable-next-line @next/next/no-img-element
                  <img
                    key={i}
                    src={imageUrl(url)}
                    alt={`job-photo-${i}`}
                    style={{
                      width: 96,
                      height: 96,
                      objectFit: 'cover',
                      borderRadius: 8,
                      border: '1px solid var(--line-soft)',
                    }}
                    onError={(e) => {
                      (e.currentTarget as HTMLImageElement).style.display = 'none';
                    }}
                  />
                ))}
              </div>
            </div>
          )}

          {/* Address + real map (we use the real AddressMap, not the SVG sketch
              from the prototype, since this view is wired to live data). */}
          {job.address && (
            <div>
              <div
                className="font-mono uppercase"
                style={{
                  fontSize: 10,
                  letterSpacing: '0.08em',
                  opacity: 0.55,
                  marginBottom: 10,
                }}
              >
                {t('common.address') || 'Location'}
              </div>
              <div
                className="inline-flex items-center"
                style={{ fontSize: 13, opacity: 0.75, marginBottom: 10, gap: 6 }}
              >
                <MapPin style={{ width: 13, height: 13 }} />
                {job.address}
              </div>
              <AddressMap address={job.address} />
            </div>
          )}

          {/* Applicants list — owner view only */}
          {isOwner && job.bids.length > 0 && (
            <div className="flex flex-col" style={{ gap: 8 }}>
              <div
                className="font-mono uppercase"
                style={{
                  fontSize: 10,
                  letterSpacing: '0.08em',
                  opacity: 0.55,
                }}
              >
                {t('jobs.bidsTitle')} ({job.bids.length})
              </div>
              {job.bids.map((bid) => (
                <BidCard
                  key={bid.id}
                  bid={bid}
                  isJobOwner={isOwner}
                  onSendOffer={
                    !hasOutstandingOffer && bid.status === BidStatus.Pending && onSendOffer
                      ? (bidId) => onSendOffer(job.id, bidId)
                      : undefined
                  }
                />
              ))}
            </div>
          )}
        </div>
      )}

      {/* Responsive — same collapse rules as the public Jobs page */}
      <style>{`
        @media (max-width: 720px) {
          .dash-job-row { grid-template-columns: 100px minmax(0, 1fr) !important; }
          .dash-job-rail {
            grid-column: 1 / -1;
            border-left: none !important;
            border-top: 1px dashed var(--line-soft);
            flex-direction: row !important;
            justify-content: space-between !important;
            align-items: center !important;
            flex-wrap: wrap !important;
          }
        }
      `}</style>
    </article>
  );
}
