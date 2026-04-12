'use client';

import { JobRequestDto } from '@/lib/types';
import { TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { timeAgo, formatGEL } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { StatusBadge } from '@/components/ui/StatusBadge';

interface JobRequestCardProps {
  job: JobRequestDto;
  onClick?: () => void;
}

export function JobRequestCard({ job, onClick }: JobRequestCardProps) {
  const { t, locale } = useLanguage();

  return (
    <GlassCard hover className="p-5 cursor-pointer" onClick={onClick}>
      <div className="flex items-center justify-between mb-3">
        <div className="flex items-center gap-2">
          <span className="px-2 py-0.5 bg-navy-700/50 border border-white/5 rounded-md text-xs text-slate-400">
            {TRADE_ICONS[job.tradeType]} {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
          </span>
          {job.subCategory && (
            <span className="text-xs text-white/70 bg-white/5 px-2 py-0.5 rounded-full">
              {job.subCategory}
            </span>
          )}
          <StatusBadge status={job.status} type="job" />
        </div>
        <span className="text-slate-500 text-xs">{timeAgo(job.createdAt, locale)}</span>
      </div>

      <p className="text-slate-300 text-sm line-clamp-3 mb-3">
        {job.description}
      </p>

      <div className="flex items-center justify-between">
        {job.budget ? (
          <span className="text-amber-400 text-sm font-semibold">
            {formatGEL(job.budget)}
          </span>
        ) : (
          <span className="text-slate-500 text-xs">{t('jobs.noBudget')}</span>
        )}
        <span className="text-slate-400 text-xs">
          {job.bidCount} {t('jobs.bidCount')}
        </span>
      </div>
    </GlassCard>
  );
}
