'use client';

import { JobRequestDto } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { timeAgo, formatGEL } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { TradeIcon } from '@/components/ui/TradeIcon';

interface JobRequestCardProps {
  job: JobRequestDto;
  onClick?: () => void;
}

export function JobRequestCard({ job, onClick }: JobRequestCardProps) {
  const { t, locale } = useLanguage();

  return (
    <div
      className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[14px] p-4 shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none transition-all duration-200 hover:shadow-md hover:-translate-y-[1px] cursor-pointer"
      onClick={onClick}
    >
      <div className="flex items-center gap-3 mb-2">
        <TradeIcon trade={job.tradeType} size="sm" />
        <div className="flex items-center gap-2 flex-1 min-w-0">
          <span className="text-sm font-semibold text-stone-900 dark:text-stone-100 truncate">
            {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
          </span>
          {job.subCategory && (
            <span className="text-xs text-stone-500 dark:text-stone-400 bg-stone-100 dark:bg-stone-800 px-2 py-0.5 rounded-full shrink-0">
              {job.subCategory}
            </span>
          )}
          <StatusBadge status={job.status} type="job" />
        </div>
        <span className="text-stone-400 dark:text-stone-500 text-xs shrink-0">{timeAgo(job.createdAt, locale)}</span>
      </div>

      <p className="text-stone-500 dark:text-stone-400 text-sm line-clamp-2 mb-2.5">
        {job.description}
      </p>

      <div className="flex items-center justify-between">
        {job.budget ? (
          <span className="text-amber-600 dark:text-amber-400 text-sm font-semibold">
            {formatGEL(job.budget)}
          </span>
        ) : (
          <span className="text-stone-400 dark:text-stone-500 text-xs">{t('jobs.noBudget')}</span>
        )}
        <span className="text-stone-400 dark:text-stone-500 text-xs">
          {job.bidCount} {t('jobs.bidCount')}
        </span>
      </div>
    </div>
  );
}
