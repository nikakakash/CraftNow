'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { BookingStatus } from '@/lib/types';
import type { BookingDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { Chip } from '@/components/editorial/Chip';
import { CreditPurchaseModal } from '@/components/credits/CreditPurchaseModal';
import { BookingRow } from './BookingRow';

type SortMode = 'newest' | 'oldest' | 'date';
type FilterStatus = BookingStatus | 'all';

const PAGE_SIZE = 20;

interface CraftsmanOrdersTabProps {
  highlightId?: string | null;
}

export function CraftsmanOrdersTab({ highlightId }: CraftsmanOrdersTabProps = {}) {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [filter, setFilter] = useState<FilterStatus>('all');
  const [sort, setSort] = useState<SortMode>('newest');

  // Coin balance + cost for accepting bookings. Direct bookings carry no budget, so they
  // always fall in the base tier — unlike job offers, whose cost is per-job. Starts at 0 so
  // the pre-check below can never block an accept before the real cost has loaded.
  const [balance, setBalance] = useState(0);
  const [acceptCost, setAcceptCost] = useState(0);
  const [showPurchase, setShowPurchase] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    api.credits.balance().then((b) => {
      setAcceptCost(b.baseAcceptCost ?? 0);
      setBalance(b.balance);
    }).catch(() => {});
  }, []);

  const refreshBalance = useCallback(() => {
    api.credits.balance().then((b) => setBalance(b.balance)).catch(() => {});
  }, []);

  const fetchBookings = useCallback(async (requestedPage: number) => {
    const isFirst = requestedPage === 1;
    if (isFirst) setLoading(true); else setLoadingMore(true);
    try {
      const data = await api.bookings.my({ page: requestedPage, pageSize: PAGE_SIZE });
      setBookings((prev) => isFirst ? data.items : [...prev, ...data.items]);
      setTotalCount(data.totalCount);
      setPage(requestedPage);
    } catch { /* silently handle */ }
    finally {
      if (isFirst) setLoading(false); else setLoadingMore(false);
    }
  }, []);

  useEffect(() => { fetchBookings(1); }, [fetchBookings]);

  // Scroll + highlight the deep-linked booking after data loads.
  useEffect(() => {
    if (loading || !highlightId) return;
    const target = document.getElementById(`booking-${highlightId}`);
    if (!target) return;
    const id = window.setTimeout(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 60);
    return () => window.clearTimeout(id);
  }, [loading, highlightId, bookings.length]);

  const handleStatusUpdate = useCallback(async (id: string, status: BookingStatus) => {
    setError('');

    // Pre-check: accepting costs coins — if insufficient, show purchase modal.
    if (status === BookingStatus.Accepted && balance < acceptCost) {
      setShowPurchase(true);
      return;
    }

    // Optimistic: flip the row's status straight away so the button responds on the
    // first tap. Previously this awaited the mutation AND a full list refetch — two
    // sequential round-trips before anything moved on screen.
    const previous = bookings;
    setBookings((prev) => prev.map((b) => (b.id === id ? { ...b, status } : b)));

    try {
      const updated = await api.bookings.updateStatus(id, { status });
      // Reconcile from the server — it may have set fields we can't derive locally.
      setBookings((prev) => prev.map((b) => (b.id === id ? updated : b)));
      // Coins were spent on accept — refresh the cached balance.
      if (status === BookingStatus.Accepted) refreshBalance();
    } catch (e) {
      setBookings(previous);
      setError(errMsg(e));
    }
  }, [bookings, balance, acceptCost, refreshBalance, errMsg]);

  const hasMore = bookings.length < totalCount;

  // Filter + sort (client-side on loaded data)
  const displayed = useMemo(() => {
    let list = filter === 'all'
      ? bookings
      : bookings.filter((b) => b.status === filter);

    if (sort === 'newest') {
      list = [...list].sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime());
    } else if (sort === 'oldest') {
      list = [...list].sort((a, b) => new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime());
    } else {
      list = [...list].sort((a, b) => new Date(a.preferredDate).getTime() - new Date(b.preferredDate).getTime());
    }

    return list;
  }, [bookings, filter, sort]);

  const filterOptions: { key: FilterStatus; label: string }[] = [
    { key: 'all', label: t('dashboard.filterAll') },
    { key: BookingStatus.Pending, label: t('dashboard.filterPending') },
    { key: BookingStatus.Accepted, label: t('dashboard.filterAccepted') },
    { key: BookingStatus.Completed, label: t('dashboard.filterCompleted') },
    { key: BookingStatus.Rejected, label: t('dashboard.filterRejected') },
  ];

  const counts = useMemo(() => {
    const m = new Map<FilterStatus, number>();
    m.set('all', bookings.length);
    for (const b of bookings) {
      m.set(b.status, (m.get(b.status) ?? 0) + 1);
    }
    return m;
  }, [bookings]);

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (bookings.length === 0) {
    return <EmptyState message={t('dashboard.noOrders')} icon={'📦'} />;
  }

  return (
    <div className="flex flex-col gap-4">
      {/* Error banner */}
      {error && (
        <div
          className="px-4 py-3 rounded-xl text-sm font-medium"
          style={{ background: 'rgba(211,74,56,0.08)', color: '#D34A38', border: '1px solid rgba(211,74,56,0.2)' }}
        >
          {error}
        </div>
      )}

      {/* Filter + Sort bar */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div className="flex flex-wrap items-center gap-1.5">
          {filterOptions.map((opt) => {
            const count = counts.get(opt.key) ?? 0;
            return (
              <Chip
                key={String(opt.key)}
                active={filter === opt.key}
                onClick={() => setFilter(opt.key)}
              >
                {opt.label}
                {count > 0 && (
                  <span
                    className="font-mono text-[10px]"
                    style={{ opacity: filter === opt.key ? 0.8 : 0.45 }}
                  >
                    {count}
                  </span>
                )}
              </Chip>
            );
          })}
        </div>

        <select
          value={sort}
          onChange={(e) => setSort(e.target.value as SortMode)}
          className="text-sm rounded-lg border px-3 py-2 bg-white dark:bg-stone-800 dark:text-stone-200 cursor-pointer"
          style={{ borderColor: 'var(--line-soft)', color: 'var(--ink)' }}
        >
          <option value="newest">{t('dashboard.sortNewest')}</option>
          <option value="oldest">{t('dashboard.sortOldest')}</option>
          <option value="date">{t('dashboard.sortByDate')}</option>
        </select>
      </div>

      {/* Booking list */}
      {displayed.length === 0 ? (
        <div className="text-center py-10 text-stone-400 text-sm">
          {t('dashboard.noOrders')}
        </div>
      ) : (
        <div className="flex flex-col gap-3">
          {displayed.map((booking) => (
            <BookingRow
              key={booking.id}
              booking={booking}
              isCustomer={false}
              highlighted={highlightId === booking.id}
              onStatusUpdate={handleStatusUpdate}
              acceptCost={acceptCost}
            />
          ))}
        </div>
      )}

      {/* Load more */}
      {hasMore && (
        <div className="flex justify-center pt-2">
          <button
            onClick={() => fetchBookings(page + 1)}
            disabled={loadingMore}
            className="px-6 py-2.5 rounded-full text-sm font-medium transition-colors"
            style={{
              border: '1.5px solid var(--line-soft)',
              color: 'var(--ink)',
              opacity: loadingMore ? 0.5 : 1,
            }}
          >
            {loadingMore ? <Spinner size="sm" /> : t('jobs.loadMore')}
          </button>
        </div>
      )}

      {/* Coin purchase — opened when the craftsman lacks coins to accept */}
      <CreditPurchaseModal
        isOpen={showPurchase}
        onClose={() => { setShowPurchase(false); refreshBalance(); }}
      />
    </div>
  );
}
