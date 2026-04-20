'use client';

import { useCallback, useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { BookingStatus } from '@/lib/types';
import type { BookingDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { BookingRow } from './BookingRow';

export function CraftsmanOrdersTab() {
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
          onStatusUpdate={handleStatusUpdate}
        />
      ))}
    </div>
  );
}
