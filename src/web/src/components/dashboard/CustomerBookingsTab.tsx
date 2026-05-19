'use client';

import { useCallback, useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import type { BookingDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { BookingRow } from './BookingRow';

const PAGE_SIZE = 20;

interface CustomerBookingsTabProps {
  highlightId?: string | null;
}

export function CustomerBookingsTab({ highlightId }: CustomerBookingsTabProps = {}) {
  const { t } = useLanguage();
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  const fetchBookings = useCallback(async (requestedPage: number) => {
    const isFirst = requestedPage === 1;
    if (isFirst) setLoading(true); else setLoadingMore(true);
    try {
      const data = await api.bookings.my({ page: requestedPage, pageSize: PAGE_SIZE });
      setBookings((prev) => isFirst ? data.items : [...prev, ...data.items]);
      setTotalCount(data.totalCount);
      setPage(requestedPage);
    } catch (e) { if (process.env.NODE_ENV === 'development') console.error(e); }
    finally {
      if (isFirst) setLoading(false); else setLoadingMore(false);
    }
  }, []);

  useEffect(() => { fetchBookings(1); }, [fetchBookings]);

  useEffect(() => {
    if (loading || !highlightId) return;
    const target = document.getElementById(`booking-${highlightId}`);
    if (!target) return;
    const id = window.setTimeout(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 60);
    return () => window.clearTimeout(id);
  }, [loading, highlightId, bookings.length]);

  const hasMore = bookings.length < totalCount;

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (bookings.length === 0) {
    return <EmptyState message={t('dashboard.noBookings')} icon={'📅'} />;
  }

  return (
    <div className="flex flex-col gap-3">
      {bookings.map((booking) => (
        <BookingRow
          key={booking.id}
          booking={booking}
          isCustomer
          highlighted={highlightId === booking.id}
        />
      ))}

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
    </div>
  );
}
