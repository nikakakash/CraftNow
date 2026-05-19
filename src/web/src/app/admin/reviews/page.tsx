'use client';

import { useState, useEffect, useCallback } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AdminReviewDto, PaginatedResponse } from '@/lib/types';

export default function AdminReviewsPage() {
  const { t } = useLanguage();
  const [data, setData] = useState<PaginatedResponse<AdminReviewDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const fetchReviews = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.admin.reviews({ page, pageSize });
      setData(res);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
    } finally {
      setLoading(false);
    }
  }, [page]);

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

  const renderStars = (rating: number) => {
    return Array.from({ length: 5 }, (_, i) => (
      <span key={i} className={i < rating ? 'text-amber-500' : 'text-stone-300 dark:text-stone-600'}>
        &#9733;
      </span>
    ));
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.reviews')}</h1>

      {error && (
        <div role="alert" className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm">
          {error}
        </div>
      )}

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
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.reviewer')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.craftsman')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.rating')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden sm:table-cell">{t('admin.comment')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.date')}</th>
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((review: AdminReviewDto) => (
                  <tr
                    key={review.id}
                    className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors"
                  >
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
