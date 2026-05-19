'use client';

import { useState, useEffect, useCallback } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { TradeType } from '@/lib/types';
import type { AdminJobDto, PaginatedResponse } from '@/lib/types';

const JOB_STATUSES = [
  { value: 1, key: 'statuses.open' },
  { value: 2, key: 'statuses.inProgress' },
  { value: 3, key: 'statuses.completed' },
  { value: 4, key: 'statuses.cancelled' },
];

const TRADES = [
  { value: TradeType.Plumber, key: 'trades.plumber' },
  { value: TradeType.Electrician, key: 'trades.electrician' },
  { value: TradeType.Carpenter, key: 'trades.carpenter' },
  { value: TradeType.DrainCleaning, key: 'trades.drainCleaning' },
  { value: TradeType.Handyman, key: 'trades.handyman' },
  { value: TradeType.HVAC, key: 'trades.hvac' },
  { value: TradeType.Finisher, key: 'trades.finisher' },
];

export default function AdminJobsPage() {
  const { t } = useLanguage();
  const [data, setData] = useState<PaginatedResponse<AdminJobDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [statusFilter, setStatusFilter] = useState<number | undefined>(undefined);
  const [tradeFilter, setTradeFilter] = useState<number | undefined>(undefined);
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const fetchJobs = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.admin.jobs({
        status: statusFilter,
        trade: tradeFilter,
        page,
        pageSize,
      });
      setData(res);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
    } finally {
      setLoading(false);
    }
  }, [statusFilter, tradeFilter, page]);

  useEffect(() => {
    fetchJobs();
  }, [fetchJobs]);

  const handleDelete = async (jobId: string) => {
    if (!window.confirm(t('admin.confirmDelete'))) return;
    try {
      await api.admin.deleteJob(jobId);
      fetchJobs();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Delete failed');
    }
  };

  const statusBadge = (status: string) => {
    const colors: Record<string, string> = {
      Open: 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400',
      InProgress: 'bg-blue-50 dark:bg-blue-500/10 text-blue-600 dark:text-blue-400',
      Completed: 'bg-stone-100 dark:bg-stone-800 text-stone-500 dark:text-stone-400',
      Cancelled: 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400',
    };
    const statusKeyMap: Record<string, string> = {
      Open: 'statuses.open',
      InProgress: 'statuses.inProgress',
      Completed: 'statuses.completed',
      Cancelled: 'statuses.cancelled',
    };
    return (
      <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${colors[status] || 'bg-stone-100 dark:bg-stone-800 text-stone-900 dark:text-stone-100'}`}>
        {statusKeyMap[status] ? t(statusKeyMap[status]) : status}
      </span>
    );
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.jobs')}</h1>

      {error && (
        <div role="alert" className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm">
          {error}
        </div>
      )}

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <select
          value={statusFilter ?? ''}
          onChange={(e) => {
            setStatusFilter(e.target.value ? Number(e.target.value) : undefined);
            setPage(1);
          }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allStatuses')}</option>
          {JOB_STATUSES.map((s) => (
            <option key={s.value} value={s.value}>{t(s.key)}</option>
          ))}
        </select>
        <select
          value={tradeFilter ?? ''}
          onChange={(e) => {
            setTradeFilter(e.target.value ? Number(e.target.value) : undefined);
            setPage(1);
          }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allTrades')}</option>
          {TRADES.map((tr) => (
            <option key={tr.value} value={tr.value}>{t(tr.key)}</option>
          ))}
        </select>
      </div>

      {/* Table */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none overflow-hidden">
        {loading ? (
          <div className="flex justify-center py-16">
            <div className="animate-spin rounded-full h-10 w-10 border-t-2 border-amber-500" />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="text-center py-16 text-stone-500 dark:text-stone-400">{t('admin.noData')}</div>
        ) : (
          <div className="overflow-x-auto table-scroll-hint">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400">
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.customer')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.trade')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.subCategory')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.status')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden sm:table-cell">{t('admin.bids')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.budget')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.created')}</th>
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((job: AdminJobDto) => (
                  <tr
                    key={job.id}
                    className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors"
                  >
                    <td className="py-3 px-4 text-stone-900 dark:text-stone-100">{job.customerName}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300">{job.tradeType}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">{job.subCategory || '-'}</td>
                    <td className="py-3 px-4">{statusBadge(job.status)}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden sm:table-cell">{job.bidCount}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell">
                      {job.budget ? `${job.budget} GEL` : '-'}
                    </td>
                    <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden md:table-cell">
                      {new Date(job.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right">
                      <button
                        onClick={() => handleDelete(job.id)}
                        className="px-2 py-1 rounded text-xs font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 transition-colors"
                      >
                        {t('admin.delete')}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Pagination */}
      {data && data.totalPages > 1 && (
        <div className="flex items-center justify-center gap-4">
          <button
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            disabled={page <= 1}
            className="px-4 py-2 rounded-lg text-sm bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 text-stone-700 dark:text-stone-300 hover:bg-stone-50 dark:hover:bg-stone-800 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          >
            {t('admin.previous')}
          </button>
          <span className="text-sm text-stone-500 dark:text-stone-400">
            {t('admin.page')} {page} {t('admin.of')} {data.totalPages}
          </span>
          <button
            onClick={() => setPage((p) => Math.min(data.totalPages, p + 1))}
            disabled={page >= data.totalPages}
            className="px-4 py-2 rounded-lg text-sm bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 text-stone-700 dark:text-stone-300 hover:bg-stone-50 dark:hover:bg-stone-800 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          >
            {t('admin.next')}
          </button>
        </div>
      )}
    </div>
  );
}
