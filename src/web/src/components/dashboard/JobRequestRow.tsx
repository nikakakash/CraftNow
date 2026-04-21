'use client';

import { useEffect, useState } from 'react';
import { JobRequestDto, BidStatus, JobRequestStatus } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { formatGEL, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { BidCard } from '@/components/jobs/BidCard';
import { AddressMap } from '@/components/ui/AddressMap';
import { ChevronDown, MapPin } from 'lucide-react';

interface JobRequestRowProps {
  job: JobRequestDto;
  isOwner: boolean;
  /**
   * When true, auto-expands on mount and renders an accent ring so the viewer
   * can immediately see which row the link targeted. Used by bid notifications
   * that deep-link into the dashboard.
   */
  highlighted?: boolean;
  onAcceptBid?: (jobId: string, bidId: string) => void;
  onComplete?: (jobId: string) => void;
  onDelete?: (jobId: string) => void;
}

export function JobRequestRow({ job, isOwner, highlighted = false, onAcceptBid, onComplete, onDelete }: JobRequestRowProps) {
  const [expanded, setExpanded] = useState(highlighted);
  const { t } = useLanguage();

  // If `highlighted` flips after mount (e.g. a second notification arrives),
  // re-expand so the fresh target is immediately readable.
  useEffect(() => {
    if (highlighted) setExpanded(true);
  }, [highlighted]);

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
              {job.bids.map((bid) => (
                <BidCard
                  key={bid.id}
                  bid={bid}
                  isJobOwner={isOwner}
                  onAccept={
                    bid.status === BidStatus.Pending && onAcceptBid
                      ? (bidId) => onAcceptBid(job.id, bidId)
                      : undefined
                  }
                />
              ))}
            </>
          )}
        </div>
      )}
    </div>
  );
}
