'use client';

import { useCallback, useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { BookingStatus } from '@/lib/types';
import type { BookingDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { BookingRow } from './BookingRow';

interface CraftsmanOrdersTabProps {
  /**
   * Booking id to scroll + highlight on mount. Fed by `?highlight=` on
   * "new booking request" / "customer paid" / "refund requested" notifications
   * (see `BookingService`, `PaymentsService`).
   */
  highlightId?: string | null;
}

export function CraftsmanOrdersTab({ highlightId }: CraftsmanOrdersTabProps = {}) {
  const { t } = useLanguage();
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchBookings = useCallback(async () => {
    try {
      setBookings(await api.bookings.my());
    } catch { /* silently handle */ }
    finally { setLoading(false); }
  }, []);

  useEffect(() => { fetchBookings(); }, [fetchBookings]);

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

  const handleStatusUpdate = async (id: string, status: BookingStatus) => {
    try { await api.bookings.updateStatus(id, { status }); await fetchBookings(); } catch {}
  };

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (bookings.length === 0) {
    return <EmptyState message={t('dashboard.noOrders')} icon={'\uD83D\uDCE6'} />;
  }

  return (
    <div className="flex flex-col gap-3">
      {bookings.map((booking) => (
        <BookingRow
          key={booking.id}
          booking={booking}
          isCustomer={false}
          highlighted={highlightId === booking.id}
          onStatusUpdate={handleStatusUpdate}
        />
      ))}
    </div>
  );
}
