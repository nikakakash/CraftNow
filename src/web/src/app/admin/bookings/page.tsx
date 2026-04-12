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
      1: 'bg-yellow-500/20 text-yellow-400',
      2: 'bg-green-500/20 text-green-400',
      3: 'bg-red-500/20 text-red-400',
      4: 'bg-blue-500/20 text-blue-400',
      5: 'bg-slate-500/20 text-slate-400',
    };
    const statusItem = BOOKING_STATUSES.find((s) => s.value === status);
    return (
      <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${colors[status] || 'bg-white/10 text-white'}`}>
        {statusItem ? t(statusItem.key) : status}
      </span>
    );
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-white">{t('admin.bookings')}</h1>

      {/* Status filter */}
      <div className="flex gap-3">
        <select
          value={statusFilter ?? ''}
          onChange={(e) => {
            setStatusFilter(e.target.value ? Number(e.target.value) : undefined);
            setPage(1);
          }}
          className="bg-white/5 border border-white/10 rounded-lg px-4 py-2.5 text-sm text-white focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allStatuses')}</option>
          {BOOKING_STATUSES.map((s) => (
            <option key={s.value} value={s.value}>{t(s.key)}</option>
          ))}
        </select>
      </div>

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
                  <th className="text-left py-3 px-4">{t('admin.customer')}</th>
                  <th className="text-left py-3 px-4 hidden md:table-cell">{t('admin.craftsman')}</th>
                  <th className="text-left py-3 px-4 hidden lg:table-cell">{t('admin.trade')}</th>
                  <th className="text-left py-3 px-4">{t('admin.status')}</th>
                  <th className="text-left py-3 px-4 hidden sm:table-cell">{t('admin.date')}</th>
                  <th className="text-left py-3 px-4 hidden lg:table-cell">{t('admin.description')}</th>
                  <th className="text-left py-3 px-4 hidden md:table-cell">{t('admin.created')}</th>
                  <th className="text-right py-3 px-4">{t('admin.forceStatus')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((booking: any) => (
                  <tr
                    key={booking.id}
                    className="border-b border-white/5 hover:bg-white/5 transition-colors"
                  >
                    <td className="py-3 px-4 text-white">{booking.customerName}</td>
                    <td className="py-3 px-4 text-slate-300 hidden md:table-cell">{booking.craftsmanName}</td>
                    <td className="py-3 px-4 text-slate-300 hidden lg:table-cell">{booking.tradeType}</td>
                    <td className="py-3 px-4">{statusBadge(booking.status)}</td>
                    <td className="py-3 px-4 text-slate-400 hidden sm:table-cell">
                      {booking.preferredDate ? new Date(booking.preferredDate).toLocaleDateString() : '-'}
                    </td>
                    <td className="py-3 px-4 text-slate-300 hidden lg:table-cell max-w-[200px] truncate">
                      {booking.description}
                    </td>
                    <td className="py-3 px-4 text-slate-400 hidden md:table-cell">
                      {new Date(booking.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right">
                      <select
                        value=""
                        onChange={(e) => {
                          if (e.target.value) handleStatusChange(booking.id, Number(e.target.value));
                        }}
                        className="bg-white/5 border border-white/10 rounded px-2 py-1 text-xs text-white focus:outline-none focus:border-amber-500/50"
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
