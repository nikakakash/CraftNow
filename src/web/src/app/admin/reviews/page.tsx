'use client';

import { useState, useEffect, useCallback } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';

export default function AdminReviewsPage() {
  const { t } = useLanguage();
  const [data, setData] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const fetchReviews = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.admin.reviews({ page, pageSize });
      setData(res);
    } catch {
      // ignore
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
    } catch {
      // ignore
    }
  };

  const renderStars = (rating: number) => {
    return Array.from({ length: 5 }, (_, i) => (
      <span key={i} className={i < rating ? 'text-amber-400' : 'text-slate-600'}>
        &#9733;
      </span>
    ));
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-white">{t('admin.reviews')}</h1>

      {/* Table */}
      <div className="glass rounded-xl overflow-hidden">
        {loading ? (
          <div className="flex justify-center py-16">
            <div className="animate-spin rounded-full h-10 w-10 border-t-2 border-amber-500" />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="text-center py-16 text-slate-400">{t('admin.noData')}</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-white/10 text-slate-400">
                  <th className="text-left py-3 px-4">{t('admin.reviewer')}</th>
                  <th className="text-left py-3 px-4 hidden md:table-cell">{t('admin.craftsman')}</th>
                  <th className="text-left py-3 px-4">{t('admin.rating')}</th>
                  <th className="text-left py-3 px-4 hidden sm:table-cell">{t('admin.comment')}</th>
                  <th className="text-left py-3 px-4 hidden md:table-cell">{t('admin.date')}</th>
                  <th className="text-right py-3 px-4">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((review: any) => (
                  <tr
                    key={review.id}
                    className="border-b border-white/5 hover:bg-white/5 transition-colors"
                  >
                    <td className="py-3 px-4 text-white">{review.reviewerName}</td>
                    <td className="py-3 px-4 text-slate-300 hidden md:table-cell">
                      {review.craftsmanName || '-'}
                    </td>
                    <td className="py-3 px-4">
                      <div className="flex">{renderStars(review.rating)}</div>
                    </td>
                    <td className="py-3 px-4 text-slate-300 hidden sm:table-cell max-w-[250px] truncate">
                      {review.comment || '-'}
                    </td>
                    <td className="py-3 px-4 text-slate-400 hidden md:table-cell">
                      {new Date(review.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right">
                      <button
                        onClick={() => handleDelete(review.id)}
                        className="px-2 py-1 rounded text-xs font-medium bg-red-500/20 text-red-400 hover:bg-red-500/30 transition-colors"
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
            className="px-4 py-2 rounded-lg text-sm bg-white/5 border border-white/10 text-slate-300 hover:bg-white/10 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          >
            {t('admin.previous')}
          </button>
          <span className="text-sm text-slate-400">
            {t('admin.page')} {page} {t('admin.of')} {data.totalPages}
          </span>
          <button
            onClick={() => setPage((p) => Math.min(data.totalPages, p + 1))}
            disabled={page >= data.totalPages}
            className="px-4 py-2 rounded-lg text-sm bg-white/5 border border-white/10 text-slate-300 hover:bg-white/10 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          >
            {t('admin.next')}
          </button>
        </div>
      )}
    </div>
  );
}
