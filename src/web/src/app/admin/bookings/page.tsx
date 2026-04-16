'use client';

import { useState, useEffect, useCallback } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';

const BOOKING_STATUSES = [
  { value: 1, key: 'statuses.pending' },
  { value: 2, key: 'statuses.accepted' },
  { value: 3, key: 'statuses.rejected' },
  { value: 4, key: 'statuses.completed' },
  { value: 5, key: 'statuses.cancelled' },
];

export default function AdminBookingsPage() {
  const { t } = useLanguage();
  const [data, setData] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const [statusFilter, setStatusFilter] = useState<number | undefined>(undefined);
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const fetchBookings = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.admin.bookings({
        status: statusFilter,
        page,
        pageSize,
      });
      setData(res);
    } catch {
      // ignore
    } finally {
      setLoading(false);
    }
  }, [statusFilter, page]);

  useEffect(() => {
    fetchBookings();
  }, [fetchBookings]);

  const handleStatusChange = async (bookingId: string, newStatus: number) => {
    try {
      await api.admin.updateBookingStatus(bookingId, newStatus);
      fetchBookings();
    } catch {
      // ignore
    }
  };

  const statusBadge = (status: number) => {
    const colors: Record<number, string> = {
      1: 'bg-yellow-50 dark:bg-yellow-500/10 text-yellow-600 dark:text-yellow-400',
      2: 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400',
      3: 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400',
      4: 'bg-blue-50 dark:bg-blue-500/10 text-blue-600 dark:text-blue-400',
      5: 'bg-stone-100 dark:bg-stone-800 text-stone-500 dark:text-stone-400',
    };
    const statusItem = BOOKING_STATUSES.find((s) => s.value === status);
    return (
      <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${colors[status] || 'bg-stone-100 dark:bg-stone-800 text-stone-900 dark:text-stone-100'}`}>
        {statusItem ? t(statusItem.key) : status}
      </span>
    );
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.bookings')}</h1>

      {/* Status filter */}
      <div className="flex gap-3">
        <select
          value={statusFilter ?? ''}
          onChange={(e) => {
            setStatusFilter(e.target.value ? Number(e.target.value) : undefined);
            setPage(1);
          }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allStatuses')}</option>
          {BOOKING_STATUSES.map((s) => (
            <option key={s.value} value={s.value}>{t(s.key)}</option>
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
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400">
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.customer')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.craftsman')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.trade')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.status')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden sm:table-cell">{t('admin.date')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.description')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.created')}</th>
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.forceStatus')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((booking: any) => (
                  <tr
                    key={booking.id}
                    className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors"
                  >
                    <td className="py-3 px-4 text-stone-900 dark:text-stone-100">{booking.customerName}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">{booking.craftsmanName}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell">{booking.tradeType}</td>
                    <td className="py-3 px-4">{statusBadge(booking.status)}</td>
                    <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden sm:table-cell">
                      {booking.preferredDate ? new Date(booking.preferredDate).toLocaleDateString() : '-'}
                    </td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell max-w-[200px] truncate">
                      {booking.description}
                    </td>
                    <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden md:table-cell">
                      {new Date(booking.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right">
                      <select
                        value=""
                        onChange={(e) => {
                          if (e.target.value) handleStatusChange(booking.id, Number(e.target.value));
                        }}
                        className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded px-2 py-1 text-xs text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
                      >
                        <option value="">--</option>
                        {BOOKING_STATUSES.map((s) => (
                          <option key={s.value} value={s.value}>{t(s.key)}</option>
                        ))}
                      </select>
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
