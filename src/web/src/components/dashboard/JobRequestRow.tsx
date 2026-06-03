'use client';

import { useEffect, useState } from 'react';
import { JobRequestDto, BidDto, BidStatus, JobRequestStatus } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { formatGEL, formatDateTime, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { BidCard } from '@/components/jobs/BidCard';
import { AddressMap } from '@/components/ui/AddressMap';
import { ChevronDown, MapPin, Phone, Calendar } from 'lucide-react';

interface JobRequestRowProps {
  job: JobRequestDto;
  isOwner: boolean;
  /**
   * When set, renders the craftsman-bid card layout instead of the generic
   * job row. The bid object is the craftsman's own bid on this job.
   */
  myBid?: BidDto;
  highlighted?: boolean;
  /** Client action: send an offer to a selected applicant. */
  onSendOffer?: (jobId: string, bidId: string) => void;
  /** Craftsman action: accept (charges coins) or decline a received offer. */
  onRespondOffer?: (jobId: string, bidId: string, accept: boolean) => void;
  /** Coins charged when a craftsman accepts — shown in the accept button. */
  offerAcceptCost?: number;
  onComplete?: (jobId: string) => void;
  onDelete?: (jobId: string) => void;
}

export function JobRequestRow({ job, isOwner, myBid, highlighted = false, onSendOffer, onRespondOffer, offerAcceptCost, onComplete, onDelete }: JobRequestRowProps) {
  const [expanded, setExpanded] = useState(highlighted);
  const { t } = useLanguage();

  useEffect(() => {
    if (highlighted) setExpanded(true);
  }, [highlighted]);

  // ── Craftsman "My Bids" view ────────────────────────────────────────
  if (myBid) {
    const hasExpandContent = job.address || (job.imageUrls && job.imageUrls.length > 0);

    return (
      <div className="flex flex-col gap-2" id={`job-${job.id}`}>
        <div
          className={`bg-white dark:bg-stone-800/80 border rounded-[12px] p-4 sm:p-5 transition-all duration-200 ${
            highlighted
              ? 'border-amber-500 ring-2 ring-amber-500/25'
              : 'border-[#e8e2d6] dark:border-stone-700/50'
          }`}
        >
          {/* Header: Trade icon + Customer name + Bid status + Chevron */}
          <div
            className="flex items-center gap-3 cursor-pointer"
            role="button"
            tabIndex={0}
            aria-expanded={expanded}
            onClick={() => setExpanded((prev) => !prev)}
            onKeyDown={(e) => {
              if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                setExpanded((prev) => !prev);
              }
            }}
          >
            <TradeIcon trade={job.tradeType} size="sm" />
            <div className="flex-1 min-w-0">
              <p className="text-stone-900 dark:text-stone-100 text-base font-semibold truncate">
                {job.customerName || t(`trades.${TRADE_KEYS[job.tradeType]}`)}
              </p>
              <p className="text-stone-500 dark:text-stone-400 text-xs">
                {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
              </p>
            </div>
            <div className="flex items-center gap-2 shrink-0">
              <StatusBadge status={myBid.status} type="bid" />
              {hasExpandContent && (
                <ChevronDown className={`w-4 h-4 text-stone-400 transition-transform duration-200 ${expanded ? 'rotate-180' : ''}`} />
              )}
            </div>
          </div>

          {/* Contact info — customer phone, only once the deal is sealed (isUnlocked). */}
          {job.isUnlocked && job.contactPhone && (
            <div className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-1.5">
              {job.contactPhone && (
                <a
                  href={`tel:${job.contactPhone}`}
                  className="inline-flex items-center gap-1.5 text-sm font-medium text-amber-600 dark:text-amber-400 hover:text-amber-700 dark:hover:text-amber-300 transition-colors"
                  onClick={(e) => e.stopPropagation()}
                >
                  <Phone className="w-4 h-4" />
                  {job.contactPhone}
                </a>
              )}
            </div>
          )}

          {/* Address + Date */}
          <div className="mt-2.5 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-stone-500 dark:text-stone-400">
            {job.address && (
              <span className="inline-flex items-center gap-1">
                <MapPin className="w-3.5 h-3.5 shrink-0" />
                <span className="truncate max-w-[300px]">{job.address}</span>
              </span>
            )}
            {job.preferredDate && (
              <span className="inline-flex items-center gap-1">
                <Calendar className="w-3.5 h-3.5 shrink-0" />
                {formatDateTime(job.preferredDate)}
              </span>
            )}
          </div>

          {/* Job description — up to 3 lines */}
          {job.description && (
            <p className="mt-3 text-sm text-stone-700 dark:text-stone-300 leading-relaxed line-clamp-3">
              {job.description}
            </p>
          )}

          {/* My bid summary */}
          <div
            className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-1.5 pt-3"
            style={{ borderTop: '1px solid var(--line-soft)' }}
          >
            <span className="text-sm">
              <span className="text-stone-500 dark:text-stone-400">{t('bids.price')}:</span>{' '}
              <span className="text-amber-600 dark:text-amber-400 font-bold">{formatGEL(myBid.price)}</span>
            </span>
            {job.budget && (
              <span className="text-sm">
                <span className="text-stone-500 dark:text-stone-400">{t('jobs.budget')}:</span>{' '}
                <span className="font-medium">{formatGEL(job.budget)}</span>
              </span>
            )}
            {myBid.proposedDate && (
              <span className="text-sm text-stone-500 dark:text-stone-400 inline-flex items-center gap-1">
                <Calendar className="w-3 h-3" />
                {formatDateTime(myBid.proposedDate)}
              </span>
            )}
          </div>

          {/* Offer received → accept (charges coins, reveals contact) or decline */}
          {myBid.status === BidStatus.Offered && onRespondOffer && (
            <div className="mt-4 pt-3 flex flex-col gap-2" style={{ borderTop: '1px solid var(--line-soft)' }}>
              <p className="text-xs text-stone-500 dark:text-stone-400">
                {t('offers.acceptHint').replace('{coins}', String(offerAcceptCost ?? 4))}
              </p>
              <div className="flex items-center gap-2">
                <button
                  onClick={(e) => { e.stopPropagation(); onRespondOffer(job.id, myBid.id, true); }}
                  className="px-4 py-2 rounded-lg text-sm font-semibold text-white transition-opacity hover:opacity-90"
                  style={{ background: 'var(--accent)' }}
                >
                  {t('offers.acceptCoins').replace('{coins}', String(offerAcceptCost ?? 4))}
                </button>
                <button
                  onClick={(e) => { e.stopPropagation(); onRespondOffer(job.id, myBid.id, false); }}
                  className="px-4 py-2 rounded-lg text-sm font-medium"
                  style={{ border: '1.5px solid var(--line-soft)', color: 'var(--ink)' }}
                >
                  {t('offers.decline')}
                </button>
              </div>
            </div>
          )}
        </div>

        {/* Expanded: map + photos */}
        {expanded && hasExpandContent && (
          <div className="pl-6">
            <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4 flex flex-col gap-3">
              {/* Full description when expanded */}
              {job.description && (
                <p className="text-stone-700 dark:text-stone-300 text-sm">{job.description}</p>
              )}

              {job.address && (
                <div className="flex flex-col gap-2">
                  <p className="text-stone-600 dark:text-stone-400 text-sm flex items-center gap-1.5">
                    <MapPin className="w-3.5 h-3.5" /> {job.address}
                  </p>
                  <AddressMap address={job.address} />
                </div>
              )}

              {job.imageUrls && job.imageUrls.length > 0 && (
                <div>
                  <p className="text-stone-400 text-xs mb-2">{t('common.photos')}:</p>
                  <div className="flex flex-wrap gap-2">
                    {job.imageUrls.map((url, i) => (
                      <img
                        key={i}
                        src={imageUrl(url)}
                        alt={`job-photo-${i}`}
                        className="w-20 h-20 object-cover rounded-lg border border-[#e8e2d6] cursor-pointer hover:border-amber-500 transition-colors"
                      />
                    ))}
                  </div>
                </div>
              )}
            </div>
          </div>
        )}
      </div>
    );
  }

  // ── Original owner / generic view ───────────────────────────────────
  const hasExpandable = job.address || (job.imageUrls && job.imageUrls.length > 0) || (isOwner && job.bids.length > 0);

  return (
    <div className="flex flex-col gap-2" id={`job-${job.id}`}>
      <div
        className={`bg-white dark:bg-stone-800/80 border rounded-[12px] p-3.5 cursor-pointer transition-all duration-200 hover:shadow-sm ${
          highlighted
            ? 'border-amber-500 ring-2 ring-amber-500/25'
            : 'border-[#e8e2d6] dark:border-stone-700/50'
        }`}
        onClick={() => setExpanded((prev) => !prev)}
      >
        <div className="flex flex-col sm:flex-row sm:items-center gap-3">
          <div className="flex items-center gap-3 flex-1 min-w-0">
            <TradeIcon trade={job.tradeType} size="sm" />
            <div className="min-w-0">
              <p className="text-stone-700 text-sm truncate">
                {job.description}
              </p>
              <p className="text-stone-400 text-xs">
                {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
              </p>
            </div>
          </div>

          <div className="shrink-0">
            {job.budget ? (
              <span className="text-amber-600 dark:text-amber-400 text-sm font-semibold">
                {formatGEL(job.budget)}
              </span>
            ) : (
              <span className="text-stone-400 text-xs">--</span>
            )}
          </div>

          <div className="flex items-center gap-2 shrink-0">
            <StatusBadge status={job.status} type="job" />
            {isOwner && job.status === JobRequestStatus.InProgress && onComplete && (
              <button
                className="px-3 py-1.5 bg-green-50 text-green-600 rounded-lg text-xs font-semibold hover:bg-green-100 transition-all"
                onClick={(e) => { e.stopPropagation(); onComplete(job.id); }}
              >
                {t('dashboard.completeJob')}
              </button>
            )}
            {isOwner && job.status === JobRequestStatus.Open && onDelete && (
              <button
                className="px-3 py-1.5 bg-red-50 text-red-600 rounded-lg text-xs font-semibold hover:bg-red-100 transition-all"
                onClick={(e) => { e.stopPropagation(); if (confirm(t('dashboard.confirmDelete'))) onDelete(job.id); }}
              >
                {t('dashboard.deleteJob')}
              </button>
            )}
            {job.distanceKm != null && (
              <span className="text-emerald-600 dark:text-emerald-400 text-xs font-medium">
                {job.distanceKm.toFixed(1)} {t('jobs.kmAway')}
              </span>
            )}
            <span className="text-stone-400 text-xs">
              {job.bidCount} {t('jobs.bidCount')}
            </span>
            {hasExpandable && (
              <ChevronDown className={`w-4 h-4 text-stone-400 transition-transform duration-200 ${expanded ? 'rotate-180' : ''}`} />
            )}
          </div>
        </div>
      </div>

      {expanded && (
        <div className="pl-6 flex flex-col gap-2">
          {job.address && (
            <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4 flex flex-col gap-2">
              <p className="text-stone-600 text-sm flex items-center gap-1.5">
                <MapPin className="w-3.5 h-3.5" /> {job.address}
              </p>
              <AddressMap address={job.address} />
            </div>
          )}

          {job.imageUrls && job.imageUrls.length > 0 && (
            <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4">
              <p className="text-stone-400 text-xs mb-2">{t('common.photos')}:</p>
              <div className="flex flex-wrap gap-2">
                {job.imageUrls.map((url, i) => (
                  <img
                    key={i}
                    src={imageUrl(url)}
                    alt={`job-photo-${i}`}
                    className="w-20 h-20 object-cover rounded-lg border border-[#e8e2d6]"
                  />
                ))}
              </div>
            </div>
          )}

          {isOwner && job.bids.length > 0 && (
            <>
              {/* Only one offer may be outstanding at a time — hide send buttons
                  on other applicants while an offer is pending a response. */}
              {(() => {
                const hasOutstanding = job.bids.some((b) => b.status === BidStatus.Offered);
                return job.bids.map((bid) => (
                  <BidCard
                    key={bid.id}
                    bid={bid}
                    isJobOwner={isOwner}
                    onSendOffer={
                      !hasOutstanding && bid.status === BidStatus.Pending && onSendOffer
                        ? (bidId) => onSendOffer(job.id, bidId)
                        : undefined
                    }
                  />
                ));
              })()}
            </>
          )}
        </div>
      )}
    </div>
  );
}
