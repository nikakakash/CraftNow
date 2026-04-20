'use client';

import { JobRequestDto } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { SUBCATEGORIES } from '@/lib/subcategories';
import { timeAgo, formatGEL } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { translations, type Locale } from '@/lib/i18n/translations';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { TradeIcon } from '@/components/ui/TradeIcon';

// The stored `subCategory` field is the translated subcategory name at the
// time of submission (whatever locale the customer was in). Reverse-lookup
// it against the static SUBCATEGORIES catalog so we can re-render it in the
// viewer's current locale.
function lookupKey(locale: Locale, path: string): string | undefined {
  let value: unknown = translations[locale];
  for (const k of path.split('.')) {
    value = (value as Record<string, unknown>)?.[k];
    if (value === undefined) return undefined;
  }
  return typeof value === 'string' ? value : undefined;
}

function translateStoredSubCategory(
  trade: JobRequestDto['tradeType'],
  stored: string,
  t: (key: string) => string,
): string {
  const catalog = SUBCATEGORIES[trade] ?? [];
  const locales: Locale[] = ['ka', 'en', 'ru'];
  const match = catalog.find(sub =>
    locales.some(loc => lookupKey(loc, sub.nameKey) === stored),
  );
  return match ? t(match.nameKey) : stored;
}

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
              {translateStoredSubCategory(job.tradeType, job.subCategory, t)}
            </span>
          )}
          <StatusBadge status={job.status} type="job" />
        </div>
        <span className="text-stone-400 dark:text-stone-500 text-xs shrink-0">{timeAgo(job.createdAt, locale)}</span>
      </div>

      <p className="text-stone-500 dark:text-stone-400 text-sm line-clamp-2 mb-2.5">
        {job.description}
      </p>

      <div className="flex items-center justify-between gap-2">
        {job.budget ? (
          <span className="text-amber-600 dark:text-amber-400 text-sm font-semibold">
            {formatGEL(job.budget)}
          </span>
        ) : (
          <span className="text-stone-400 dark:text-stone-500 text-xs">{t('jobs.noBudget')}</span>
        )}

        <div className="flex items-center gap-2 shrink-0">
          {job.distanceKm != null && (
            <span className="text-emerald-600 dark:text-emerald-400 text-xs font-medium">
              {job.distanceKm.toFixed(1)} {t('jobs.kmAway')}
            </span>
          )}
          <span className="text-stone-400 dark:text-stone-500 text-xs">
            {job.bidCount} {t('jobs.bidCount')}
          </span>
        </div>
      </div>
    </div>
  );
}
