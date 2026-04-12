'use client';

import { useState } from 'react';
import { JobRequestDto, BidStatus, JobRequestStatus } from '@/lib/types';
import { TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { formatGEL, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { BidCard } from '@/components/jobs/BidCard';
import { AddressMap } from '@/components/ui/AddressMap';

interface JobRequestRowProps {
  job: JobRequestDto;
  isOwner: boolean;
  onAcceptBid?: (jobId: string, bidId: string) => void;
  onComplete?: (jobId: string) => void;
  onDelete?: (jobId: string) => void;
}

export function JobRequestRow({ job, isOwner, onAcceptBid, onComplete, onDelete }: JobRequestRowProps) {
  const [expanded, setExpanded] = useState(false);
  const { t } = useLanguage();

  return (
    <div className="flex flex-col gap-2">
      <GlassCard
        className="p-4 cursor-pointer"
        onClick={() => setExpanded((prev) => !prev)}
      >
        <div className="flex flex-col sm:flex-row sm:items-center gap-3">
          {/* Trade + description */}
          <div className="flex items-center gap-3 flex-1 min-w-0">
            <span className="text-lg shrink-0">
              {TRADE_ICONS[job.tradeType]}
            </span>
            <div className="min-w-0">
              <p className="text-slate-300 text-sm truncate">
                {job.description}
              </p>
              <p className="text-slate-500 text-xs">
                {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
              </p>
            </div>
          </div>

          {/* Budget */}
          <div className="shrink-0">
            {job.budget ? (
              <span className="text-amber-400 text-sm font-semibold">
                {formatGEL(job.budget)}
              </span>
            ) : (
              <span className="text-slate-500 text-xs">--</span>
            )}
          </div>

          {/* Status + bid count + complete */}
          <div className="flex items-center gap-2 shrink-0">
            <StatusBadge status={job.status} type="job" />
            {isOwner && job.status === JobRequestStatus.InProgress && onComplete && (
              <button
                className="px-3 py-1 bg-emerald-500/20 text-emerald-400 border border-emerald-500/40 rounded-lg text-xs font-semibold hover:bg-emerald-500/30 transition-all"
                onClick={(e) => { e.stopPropagation(); onComplete(job.id); }}
              >
                ✓ {t('dashboard.completeJob')}
              </button>
            )}
            {isOwner && job.status === JobRequestStatus.Open && onDelete && (
              <button
                className="px-3 py-1 bg-red-500/20 text-red-400 border border-red-500/40 rounded-lg text-xs font-semibold hover:bg-red-500/30 transition-all"
                onClick={(e) => { e.stopPropagation(); if (confirm(t('dashboard.confirmDelete'))) onDelete(job.id); }}
              >
                ✕ {t('dashboard.deleteJob')}
              </button>
            )}
            <span className="text-slate-400 text-xs">
              {job.bidCount} {t('jobs.bidCount')}
            </span>
            {(job.address || (job.imageUrls && job.imageUrls.length > 0) || (isOwner && job.bids.length > 0)) && (
              <svg
                xmlns="http://www.w3.org/2000/svg"
                className={`w-4 h-4 text-slate-400 transition-transform duration-200 ${
                  expanded ? 'rotate-180' : ''
                }`}
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={2}
                  d="M19 9l-7 7-7-7"
                />
              </svg>
            )}
          </div>
        </div>
      </GlassCard>

      {/* Expanded details section */}
      {expanded && (
        <div className="pl-6 flex flex-col gap-2">
          {/* Address + map */}
          {job.address && (
            <GlassCard className="p-4 flex flex-col gap-2">
              <p className="text-slate-300 text-sm flex items-center gap-1.5">
                <span>📍</span> {job.address}
              </p>
              <AddressMap address={job.address} />
            </GlassCard>
          )}

          {/* Photos */}
          {job.imageUrls && job.imageUrls.length > 0 && (
            <GlassCard className="p-4">
              <p className="text-slate-400 text-xs mb-2">{t('common.photos')}:</p>
              <div className="flex flex-wrap gap-2">
                {job.imageUrls.map((url, i) => (
                  <img
                    key={i}
                    src={imageUrl(url)}
                    alt={`job-photo-${i}`}
                    className="w-20 h-20 object-cover rounded-lg border border-white/10"
                  />
                ))}
              </div>
            </GlassCard>
          )}

          {/* Bids */}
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
