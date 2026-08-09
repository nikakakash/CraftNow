'use client';

import { useState, useEffect, useCallback, Fragment } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { BookingStatus } from '@/lib/types';
import type { AdminBookingDto, PaginatedResponse } from '@/lib/types';
import { useDebouncedValue } from '@/lib/hooks/useDebouncedValue';
import { ShortId } from '@/components/admin/ShortId';
import { SortableHeader } from '@/components/admin/SortableHeader';
import { StatusBadge } from '@/components/admin/StatusBadge';
import { Pagination } from '@/components/admin/Pagination';
import { ExportButton } from '@/components/admin/ExportButton';
import { ErrorBanner } from '@/components/admin/ErrorBanner';
import { exportToCsv } from '@/lib/csv-export';
import { imageUrl } from '@/lib/utils';

const BOOKING_STATUSES = [
  { value: BookingStatus.Pending, key: 'statuses.pending' },
  { value: BookingStatus.Accepted, key: 'statuses.accepted' },
  { value: BookingStatus.Rejected, key: 'statuses.rejected' },
  { value: BookingStatus.Completed, key: 'statuses.completed' },
  { value: BookingStatus.Cancelled, key: 'statuses.cancelled' },
];

export default function AdminBookingsPage() {
  const { t } = useLanguage();
  const [data, setData] = useState<PaginatedResponse<AdminBookingDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [statusFilter, setStatusFilter] = useState<number | undefined>(undefined);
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

  const fetchBookings = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.admin.bookings({
        status: statusFilter,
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
  }, [statusFilter, debouncedSearch, sortBy, sortDir, dateFrom, dateTo, page]);

  useEffect(() => {
    fetchBookings();
  }, [fetchBookings]);

  const handleStatusChange = async (bookingId: string, newStatus: number) => {
    try {
      await api.admin.updateBookingStatus(bookingId, newStatus);
      fetchBookings();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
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
        (p, ps) => api.admin.bookings({ status: statusFilter, search: debouncedSearch || undefined, sortBy, sortDir, dateFrom: dateFrom || undefined, dateTo: dateTo || undefined, page: p, pageSize: ps }),
        [
          { header: 'ID', accessor: (b) => b.id },
          { header: t('admin.customer'), accessor: (b) => b.customerName },
          { header: t('admin.craftsman'), accessor: (b) => b.craftsmanName },
          { header: t('admin.trade'), accessor: (b) => b.tradeType },
          { header: t('admin.status'), accessor: (b) => b.status },
          { header: t('admin.date'), accessor: (b) => b.preferredDate },
          { header: t('admin.description'), accessor: (b) => b.description },
          { header: t('admin.address'), accessor: (b) => b.address },
          { header: t('admin.contactPhone'), accessor: (b) => b.contactPhone },
          { header: t('admin.customerPhone'), accessor: (b) => b.customerPhone },
          { header: t('admin.craftsmanPhone'), accessor: (b) => b.craftsmanPhone },
          { header: t('admin.created'), accessor: (b) => b.createdAt },
        ],
        `bookings-${new Date().toISOString().slice(0, 10)}.csv`,
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Export failed');
    } finally {
      setExporting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.bookings')}</h1>
        <ExportButton exporting={exporting} onClick={handleExport} />
      </div>

      <ErrorBanner message={error} />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <input
          type="text"
          placeholder={t('admin.searchBookings')}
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
          {BOOKING_STATUSES.map((s) => (
            <option key={s.value} value={s.value}>{t(s.key)}</option>
          ))}
        </select>
        <input
          type="date"
          value={dateFrom}
          onChange={(e) => { setDateFrom(e.target.value); setPage(1); }}
          placeholder={t('admin.dateFrom')}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        />
        <input
          type="date"
          value={dateTo}
          onChange={(e) => { setDateTo(e.target.value); setPage(1); }}
          placeholder={t('admin.dateTo')}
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
                  <SortableHeader label={t('admin.craftsman')} field="craftsmanName" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden md:table-cell" />
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.trade')}</th>
                  <SortableHeader label={t('admin.status')} field="status" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} />
                  <SortableHeader label={t('admin.date')} field="preferredDate" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden sm:table-cell" />
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.description')}</th>
                  <SortableHeader label={t('admin.created')} field="createdAt" currentSort={sortBy} currentDir={sortDir} onSort={handleSort} className="hidden md:table-cell" />
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.forceStatus')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((booking: AdminBookingDto) => (
                  <Fragment key={booking.id}>
                    <tr
                      onClick={() => setExpandedId(expandedId === booking.id ? null : booking.id)}
                      className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors cursor-pointer"
                    >
                      <td className="py-3 px-4"><ShortId id={booking.id} /></td>
                      <td className="py-3 px-4 text-stone-900 dark:text-stone-100">{booking.customerName}</td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">{booking.craftsmanName}</td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell">{booking.tradeType}</td>
                      <td className="py-3 px-4"><StatusBadge status={booking.status} type="booking" /></td>
                      <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden sm:table-cell">
                        {booking.preferredDate ? new Date(booking.preferredDate).toLocaleDateString() : '-'}
                      </td>
                      <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell max-w-[200px] truncate">
                        {booking.description}
                      </td>
                      <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden md:table-cell">
                        {new Date(booking.createdAt).toLocaleDateString()}
                      </td>
                      <td className="py-3 px-4 text-right" onClick={(e) => e.stopPropagation()}>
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
                    {expandedId === booking.id && (
                      <tr key={`${booking.id}-detail`} className="border-b border-stone-200 dark:border-stone-700 bg-stone-50/50 dark:bg-stone-900/30">
                        <td colSpan={9} className="py-4 px-6">
                          <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
                            <div className="space-y-2">
                              <p className="text-stone-500 dark:text-stone-400 ugc-text">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.address')}:</span> {booking.address || '-'}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400 ugc-text">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.description')}:</span> {booking.description}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.contactPhone')}:</span>{' '}
                                {booking.contactPhone ? <a href={`tel:${booking.contactPhone}`} className="text-amber-600 dark:text-amber-400 hover:underline">{booking.contactPhone}</a> : '-'}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.customerPhone')}:</span>{' '}
                                {booking.customerPhone ? <a href={`tel:${booking.customerPhone}`} className="text-amber-600 dark:text-amber-400 hover:underline">{booking.customerPhone}</a> : '-'}
                              </p>
                              <p className="text-stone-500 dark:text-stone-400">
                                <span className="font-medium text-stone-700 dark:text-stone-300">{t('admin.craftsmanPhone')}:</span>{' '}
                                {booking.craftsmanPhone ? <a href={`tel:${booking.craftsmanPhone}`} className="text-amber-600 dark:text-amber-400 hover:underline">{booking.craftsmanPhone}</a> : '-'}
                              </p>
                            </div>
                            <div>
                              <p className="font-medium text-stone-700 dark:text-stone-300 mb-2">{t('admin.images')}</p>
                              {booking.imageUrls.length > 0 ? (
                                <div className="flex gap-2 flex-wrap">
                                  {booking.imageUrls.map((url, i) => (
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
