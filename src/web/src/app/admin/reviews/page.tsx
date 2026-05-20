'use client';

import { useState, useEffect, useCallback } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AdminReviewDto, PaginatedResponse } from '@/lib/types';
import { useDebouncedValue } from '@/lib/hooks/useDebouncedValue';
import { ShortId } from '@/components/admin/ShortId';
import { SortableHeader } from '@/components/admin/SortableHeader';
import { Pagination } from '@/components/admin/Pagination';
import { ExportButton } from '@/components/admin/ExportButton';
import { ErrorBanner } from '@/components/admin/ErrorBanner';
import { exportToCsv } from '@/lib/csv-export';

export default function AdminReviewsPage() {
  const { t } = useLanguage();
  const [data, setData] = useState<PaginatedResponse<AdminReviewDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const debouncedSearch = useDebouncedValue(searchQuery);
  const [minRating, setMinRating] = useState<number | undefined>(undefined);
  const [sortBy, setSortBy] = useState<string | undefined>(undefined);
  const [sortDir, setSortDir] = useState<string | undefined>(undefined);
  const [dateFrom, setDateFrom] = useState('');
  const [dateTo, setDateTo] = useState('');
  const [page, setPage] = useState(1);
  const [exporting, setExporting] = useState(false);
  const pageSize = 15;

  const fetchReviews = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.admin.reviews({
        search: debouncedSearch || undefined,
        minRating,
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
  }, [debouncedSearch, minRating, sortBy, sortDir, dateFrom, dateTo, page]);

  useEffect(() => {
    fetchReviews();
  }, [fetchReviews]);

  const handleDelete = async (reviewId: string) => {
    if (!window.confirm(t('admin.confirmDelete'))) return;
    try {
      await api.admin.deleteReview(reviewId);
      fetchReviews();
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
        (p, ps) => api.admin.reviews({ search: debouncedSearch || undefined, minRating, sortBy, sortDir, dateFrom: dateFrom || undefined, dateTo: dateTo || undefined, page: p, pageSize: ps }),
        [
          { header: 'ID', accessor: (r) => r.id },
          { header: t('admin.reviewer'), accessor: (r) => r.reviewerName },
          { header: t('admin.craftsman'), accessor: (r) => r.craftsmanName },
          { header: t('admin.rating'), accessor: (r) => r.rating },
          { header: t('admin.comment'), accessor: (r) => r.comment },
          { header: t('admin.created'), accessor: (r) => r.createdAt },
        ],
        `reviews-${new Date().toISOString().slice(0, 10)}.csv`,
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Export failed');
    } finally {
      setExporting(false);
    }
  };

  const renderStars = (rating: number) => {
    return Array.from({ length: 5 }, (_, i) => (
      <span key={i} className={i < rating ? 'text-amber-500' : 'text-stone-300 dark:text-stone-600'}>
        &#9733;
      </span>
    ));
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.reviews')}</h1>
        <ExportButton exporting={exporting} onClick={handleExport} />
      </div>

      <ErrorBanner message={error} />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <input
          type="text"
          placeholder={t('admin.searchReviews')}
          value={searchQuery}
          onChange={(e) => { setSearchQuery(e.target.value); setPage(1); }}
          maxLength={100}
          className="flex-1 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500/50"
        />
        <select
          value={minRating ?? ''}
          onChange={(e) => {
            setMinRating(e.target.value ? Number(e.target.value) : undefined);
            setPage(1);
          }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allRatings')}</option>
          {[1, 2, 3, 4, 5].map((r) => (
            <option key={r} value={r}>{r}+ ★</option>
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
                  <SortableHeader label={t('admin.reviewer')} field="reviewerName" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} />
                  <SortableHeader label={t('admin.craftsman')} field="craftsmanName" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden md:table-cell" />
                  <SortableHeader label={t('admin.rating')} field="rating" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} />
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden sm:table-cell">{t('admin.comment')}</th>
                  <SortableHeader label={t('admin.date')} field="createdAt" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden md:table-cell" />
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((review: AdminReviewDto) => (
                  <tr
                    key={review.id}
                    className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors"
                  >
                    <td className="py-3 px-4"><ShortId id={review.id} /></td>
                    <td className="py-3 px-4 text-stone-900 dark:text-stone-100">{review.reviewerName}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">
                      {review.craftsmanName || '-'}
                    </td>
                    <td className="py-3 px-4">
                      <div className="flex">{renderStars(review.rating)}</div>
                    </td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden sm:table-cell max-w-[250px] truncate">
                      {review.comment || '-'}
                    </td>
                    <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden md:table-cell">
                      {new Date(review.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right">
                      <button
                        onClick={() => handleDelete(review.id)}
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

      {data && <Pagination page={page} totalPages={data.totalPages} onPageChange={setPage} />}
    </div>
  );
}
