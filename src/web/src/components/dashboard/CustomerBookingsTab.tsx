'use client';

import { useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import type { BookingDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { BookingRow } from './BookingRow';

export function CustomerBookingsTab() {
  const { t } = useLanguage();
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.bookings.my()
      .then(setBookings)
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (bookings.length === 0) {
    return <EmptyState message={t('dashboard.noBookings')} icon={'\uD83D\uDCC5'} />;
  }

  return (
    <div className="flex flex-col gap-3">
      {bookings.map((booking) => (
        <BookingRow key={booking.id} booking={booking} isCustomer />
      ))}
    </div>
  );
}
