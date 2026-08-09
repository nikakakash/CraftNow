'use client';

import { useState, useEffect, useCallback, Fragment } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { TradeType } from '@/lib/types';
import type { AdminJobDto, PaginatedResponse } from '@/lib/types';
import { useDebouncedValue } from '@/lib/hooks/useDebouncedValue';
import { ShortId } from '@/components/admin/ShortId';
import { SortableHeader } from '@/components/admin/SortableHeader';
import { StatusBadge } from '@/components/admin/StatusBadge';
import { Pagination } from '@/components/admin/Pagination';
import { ExportButton } from '@/components/admin/ExportButton';
import { ErrorBanner } from '@/components/admin/ErrorBanner';
import { exportToCsv } from '@/lib/csv-export';
import { imageUrl } from '@/lib/utils';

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
  const [searchQuery, setSearchQuery] = useState('');
  const debouncedSearch = useDebouncedValue(searchQuery);
  const [sortBy, setSortBy] = useState<string | undefined>(undefined);
  const [sortDir, setSortDir] = useState<string | undefined>(undefined);
  const [dateFrom, setDateFrom] = useState('');
  const [dateTo, setDateTo] = useState('');
  const [page, setPage] = useState(1);
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const [exporting, setExporting] = useState(false);
  const pageSize = 15;

  const fetchJobs = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.admin.jobs({
        status: statusFilter,
        trade: tradeFilter,
        search: debouncedSearch || undefined,
        sortBy,
        sortDir,
        dateFrom: dateFrom || undefined,
        dateTo: dateTo || undefined,
        page,
        pageSize,
      });
      setData(res);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
    } finally {
      setLoading(false);
    }
  }, [statusFilter, tradeFilter, debouncedSearch, sortBy, sortDir, dateFrom, dateTo, page]);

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

  const handleSort = (field: string, dir: string | undefined) => {
    setSortBy(dir ? field : undefined);
    setSortDir(dir);
    setPage(1);
  };

  const handleExport = async () => {
    setExporting(true);
    try {
      await exportToCsv(
        (p, ps) => api.admin.jobs({ status: statusFilter, trade: tradeFilter, search: debouncedSearch || undefined, sortBy, sortDir, dateFrom: dateFrom || undefined, dateTo: dateTo || undefined, page: p, pageSize: ps }),
        [
          { header: 'ID', accessor: (j) => j.id },
          { header: t('admin.customer'), accessor: (j) => j.customerName },
          { header: t('admin.craftsman'), accessor: (j) => j.craftsmanName },
          { header: t('admin.trade'), accessor: (j) => j.tradeType },
          { header: t('admin.subCategory'), accessor: (j) => j.subCategory },
          { header: t('admin.status'), accessor: (j) => j.status },
          { header: t('admin.bids'), accessor: (j) => j.bidCount },
          { header: t('admin.budget'), accessor: (j) => j.budget },
          { header: t('admin.urgency'), accessor: (j) => j.urgency },
          { header: t('admin.address'), accessor: (j) => j.address },
          { header: t('admin.created'), accessor: (j) => j.createdAt },
        ],
        `jobs-${new Date().toISOString().slice(0, 10)}.csv`,
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Export failed');
    } finally {
      setExporting(false);
    }
  };

  const bidStatusColors: Record<string, string> = {
    Pending: 'text-yellow-600 dark:text-yellow-400',
    Accepted: 'text-green-600 dark:text-green-400',
    Rejected: 'text-red-600 dark:text-red-400',
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.jobs')}</h1>
        <ExportButton exporting={exporting} onClick={handleExport} />
      </div>

      <ErrorBanner message={error} />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <input
          type="text"
          placeholder={t('admin.searchJobs')}
          value={searchQuery}
          onChange={(e) => { setSearchQuery(e.target.value); setPage(1); }}
          maxLength={100}
          className="flex-1 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500/50"
        />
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
        <input
          type="date"
          value={dateFrom}
          onChange={(e) => { setDateFrom(e.target.value); setPage(1); }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        />
        <input
          type="date"
          value={dateTo}
          onChange={(e) => { setDateTo(e.target.value); setPage(1); }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        />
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
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.id')}</th>
                  <SortableHeader label={t('admin.customer')} field="customerName" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} />
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.craftsman')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.trade')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.subCategory')}</th>
                  <SortableHeader label={t('admin.status')} field="status" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} />
                  <SortableHeader label={t('admin.bids')} field="bidCount" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden sm:table-cell" />
                  <SortableHeader label={t('admin.budget')} field="budget" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden lg:table-cell" />
                  <SortableHeader label={t('admin.created')} field="createdAt" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden md:table-cell" />
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((job: AdminJobDto) => (
                  <Fragment key={job.id}>
                    <tr
                      onClick={() => setExpandedId(expandedId === job.id ? null : job.id)}
                      className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors cursor-pointer"
                    >
                      <td className="py-3 px-4"><ShortId id={job.id} /></td>
                      <td className="py-3 px-4 text-stone-900 dark:text-stone-100">{job.customerName}</td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">{job.craftsmanName || '-'}</td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300">{job.tradeType}</td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">{job.subCategory || '-'}</td>
                      <td className="py-3 px-4"><StatusBadge status={job.status} type="job" /></td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden sm:table-cell">{job.bidCount}</td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell">
                        {job.budget ? `${job.budget} GEL` : '-'}
                      </td>
                      <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden md:table-cell">
                        {new Date(job.createdAt).toLocaleDateString()}
                      </td>
                      <td className="py-3 px-4 text-right" onClick={(e) => e.stopPropagation()}>
                        <button
                          onClick={() => handleDelete(job.id)}
                          className="px-2 py-1 rounded text-xs font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 transition-colors"
                        >
                          {t('admin.delete')}
                        </button>
                      </td>
                    </tr>
                    {expandedId === job.id && (
                      <tr key={`${job.id}-detail`} className="border-b border-stone-200 dark:border-stone-700 bg-stone-50/50 dark:bg-stone-900/30">
                        <td colSpan={10} className="py-4 px-6">
                          <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
                            <div className="space-y-2">
                              <p className="text-stone-500 dark:text-stone-400 ugc-text">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.address')}:</span> {job.address || '-'}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400 ugc-text">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.description')}:</span> {job.description}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.urgency')}:</span> {job.urgency}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.contactPhone')}:</span>{' '}
                                {job.contactPhone ? <a href={`tel:${job.contactPhone}`} className="text-amber-600 dark:text-amber-400 hover:underline">{job.contactPhone}</a> : '-'}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.customerPhone')}:</span>{' '}
                                {job.customerPhone ? <a href={`tel:${job.customerPhone}`} className="text-amber-600 dark:text-amber-400 hover:underline">{job.customerPhone}</a> : '-'}
                              </p>
                              <div>
                                <p className="font-medium text-stone-700 dark:text-stone-300 mb-2">{t('admin.images')}</p>
                                {job.imageUrls.length > 0 ? (
                                  <div className="flex gap-2 flex-wrap">
                                    {job.imageUrls.map((url, i) => (
                                      <a key={i} href={imageUrl(url)} target="_blank" rel="noopener noreferrer">
                                        <img src={imageUrl(url)} alt="" className="h-16 w-16 object-cover rounded border border-stone-200 dark:border-stone-700" />
                                      </a>
                                    ))}
                                  </div>
                                ) : (
                                  <p className="text-stone-400 dark:text-stone-500 text-xs">{t('admin.noImages')}</p>
                                )}
                              </div>
                            </div>
                            <div>
                              <p className="font-medium text-stone-700 dark:text-stone-300 mb-2">{t('admin.bidsList')} ({job.bids.length})</p>
                              {job.bids.length > 0 ? (
                                <div className="space-y-2">
                                  {job.bids.map((bid) => (
                                    <div key={bid.id} className="p-2 rounded bg-white dark:bg-stone-800 border border-stone-200 dark:border-stone-700">
                                      <div className="flex items-center justify-between">
                                        <span className="font-medium text-stone-900 dark:text-stone-100">{bid.craftsmanName}</span>
                                        <span className={`text-xs font-medium ${bidStatusColors[bid.status] || 'text-stone-500'}`}>{bid.status}</span>
                                      </div>
                                      <div className="flex gap-4 mt-1 text-xs text-stone-500 dark:text-stone-400">
                                        <span>{bid.price} GEL</span>
                                        {bid.proposedDate && <span>{new Date(bid.proposedDate).toLocaleDateString()}</span>}
                                      </div>
                                      {bid.message && <p className="mt-1 text-xs text-stone-600 dark:text-stone-300 ugc-text">{bid.message}</p>}
                                    </div>
                                  ))}
                                </div>
                              ) : (
                                <p className="text-stone-400 dark:text-stone-500 text-xs">{t('admin.noBids')}</p>
                              )}
                            </div>
                          </div>
                        </td>
                      </tr>
                    )}
                  </Fragment>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {data && <Pagination page={page} totalPages={data.totalPages} onPageChange={setPage} />}
    </div>
  );
}
