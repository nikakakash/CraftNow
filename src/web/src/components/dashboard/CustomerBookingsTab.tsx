'use client';

import { useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import type { BookingDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { BookingRow } from './BookingRow';

interface CustomerBookingsTabProps {
  /**
   * Booking id to scroll + highlight on mount. Fed by `?highlight=` on
   * booking/payment notifications (see `BookingService`, `PaymentsService`).
   */
  highlightId?: string | null;
}

export function CustomerBookingsTab({ highlightId }: CustomerBookingsTabProps = {}) {
  const { t } = useLanguage();
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.bookings.my()
      .then(setBookings)
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  // After bookings load, scroll the matching row into view. Small paint tick
  // before measuring so the row has a real rect. Mirrors the pattern in
  // CustomerJobsTab / CraftsmanBidsTab.
  useEffect(() => {
    if (loading || !highlightId) return;
    const target = document.getElementById(`booking-${highlightId}`);
    if (!target) return;
    const id = window.setTimeout(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 60);
    return () => window.clearTimeout(id);
  }, [loading, highlightId, bookings.length]);

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (bookings.length === 0) {
    return <EmptyState message={t('dashboard.noBookings')} icon={'\uD83D\uDCC5'} />;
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
    </div>
  );
}
