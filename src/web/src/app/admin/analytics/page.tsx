'use client';

import { useEffect, useMemo, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { formatGEL } from '@/lib/utils';
import type { AnalyticsDto, DailyCount } from '@/lib/types';

type Period = 7 | 30 | 90;

function SparklineBars({ data, colorClass }: { data: DailyCount[]; colorClass: string }) {
  const max = Math.max(1, ...data.map((d) => d.count));
  return (
    <div className="flex items-end gap-[2px] h-24">
      {data.map((d) => {
        const h = Math.max(2, Math.round((d.count / max) * 100));
        return (
          <div
            key={d.date}
            title={`${d.date}: ${d.count}`}
            className={`flex-1 rounded-sm ${colorClass} transition-all`}
            style={{ height: `${h}%` }}
          />
        );
      })}
    </div>
  );
}

function StatBlock({ label, value, accent }: { label: string; value: string | number; accent?: string }) {
  return (
    <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-5">
      <div className="text-xs uppercase tracking-wide text-stone-500 dark:text-stone-400 mb-1">{label}</div>
      <div className={`text-2xl font-bold ${accent ?? 'text-stone-900 dark:text-stone-100'}`}>{value}</div>
    </div>
  );
}

export default function AnalyticsPage() {
  const { t } = useLanguage();
  const [period, setPeriod] = useState<Period>(30);
  const [data, setData] = useState<AnalyticsDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    setLoading(true);
    api.admin
      .analytics(period)
      .then(setData)
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  }, [period]);

  const maxTradeCount = useMemo(
    () => Math.max(1, ...(data?.bookingsByTrade.map((t) => t.count) ?? [1])),
    [data],
  );

  if (loading && !data) {
    return (
      <div className="flex items-center justify-center py-20">
        <div className="animate-spin rounded-full h-12 w-12 border-t-2 border-amber-500" />
      </div>
    );
  }

  if (error) {
    return <div className="text-center py-20 text-red-600 dark:text-red-400">{error}</div>;
  }

  if (!data) return null;

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.analyticsTitle')}</h1>
        <div className="flex items-center gap-2">
          <span className="text-sm text-stone-500 dark:text-stone-400">{t('admin.period')}:</span>
          {([7, 30, 90] as Period[]).map((p) => (
            <button
              key={p}
              onClick={() => setPeriod(p)}
              className={`px-3 py-1.5 rounded-lg text-sm font-medium border transition-colors ${
                period === p
                  ? 'bg-amber-500 text-white border-amber-500'
                  : 'bg-white dark:bg-stone-800 border-stone-300 dark:border-stone-700 text-stone-700 dark:text-stone-300 hover:bg-stone-50 dark:hover:bg-stone-800/60'
              }`}
            >
              {t(`admin.last${p}Days` as 'admin.last7Days' | 'admin.last30Days' | 'admin.last90Days')}
            </button>
          ))}
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
        <StatBlock label={t('admin.grossBookingValue')} value={formatGEL(data.grossBookingValue)} accent="text-amber-600 dark:text-amber-400" />
        <StatBlock label={t('admin.grossPaidValue')} value={formatGEL(data.grossPaidValue)} accent="text-emerald-600 dark:text-emerald-400" />
        <StatBlock label={t('admin.pendingPayments')} value={data.pendingPayments} />
        <StatBlock label={t('admin.paidPayments')} value={data.paidPayments} />
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-5">
          <div className="text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">{t('admin.bookings')}</div>
          <SparklineBars data={data.bookingsPerDay} colorClass="bg-amber-500" />
        </div>
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-5">
          <div className="text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">{t('admin.jobs')}</div>
          <SparklineBars data={data.jobsPerDay} colorClass="bg-blue-500" />
        </div>
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-5">
          <div className="text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">{t('admin.signups')}</div>
          <SparklineBars data={data.signupsPerDay} colorClass="bg-emerald-500" />
        </div>
      </div>

      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-6">
        <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.bookingsByTrade')}</h2>
        <div className="space-y-3">
          {data.bookingsByTrade.length === 0 && (
            <div className="text-sm text-stone-500 dark:text-stone-400">{t('admin.noData')}</div>
          )}
          {data.bookingsByTrade.map((row) => (
            <div key={row.tradeId} className="flex items-center gap-3">
              <span className="text-sm text-stone-700 dark:text-stone-300 w-32 shrink-0">{row.tradeName}</span>
              <div className="flex-1 bg-stone-100 dark:bg-stone-800 rounded-full h-6 overflow-hidden">
                <div
                  className="h-full bg-gradient-to-r from-blue-500 to-blue-600 flex items-center justify-end pr-2"
                  style={{ width: `${Math.max((row.count / maxTradeCount) * 100, 5)}%` }}
                >
                  <span className="text-xs font-medium text-white">{row.count}</span>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>

      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-6">
        <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.topCraftsmen')}</h2>
        <div className="overflow-x-auto table-scroll-hint">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400">
                <th className="text-left py-3 px-3">{t('admin.name')}</th>
                <th className="text-left py-3 px-3">{t('admin.completedBookings') || 'Completed'}</th>
                <th className="text-left py-3 px-3">{t('admin.pendingBookings') || 'Open'}</th>
                <th className="text-left py-3 px-3">{t('admin.totalReviews') || 'Reviews'}</th>
              </tr>
            </thead>
            <tbody>
              {data.topCraftsmen.length === 0 && (
                <tr>
                  <td colSpan={4} className="py-4 px-3 text-center text-stone-500 dark:text-stone-400">
                    {t('admin.noData')}
                  </td>
                </tr>
              )}
              {data.topCraftsmen.map((c) => (
                <tr key={c.id} className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors">
                  <td className="py-3 px-3 text-stone-900 dark:text-stone-100 font-medium">{c.fullName}</td>
                  <td className="py-3 px-3 text-stone-700 dark:text-stone-300">{c.completedBookings}</td>
                  <td className="py-3 px-3 text-stone-700 dark:text-stone-300">{c.openBookings}</td>
                  <td className="py-3 px-3 text-stone-700 dark:text-stone-300">
                    {c.averageRating != null ? c.averageRating.toFixed(2) : '—'} ({c.reviewCount})
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
