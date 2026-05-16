'use client';

import { useEffect, useState } from 'react';
import { BookingDto, BookingStatus } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { formatDate, formatDateTime, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { Button } from '@/components/ui/Button';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { AddressMap } from '@/components/ui/AddressMap';
import { ChevronDown, Phone, MapPin } from 'lucide-react';

interface BookingRowProps {
  booking: BookingDto;
  isCustomer: boolean;
  /**
   * When true, auto-expands on mount and renders an accent ring so the viewer
   * can immediately see which row the link targeted. H7: used by booking/payment
   * notifications that deep-link via `/dashboard?tab=X&highlight={id}`.
   */
  highlighted?: boolean;
  onStatusUpdate?: (id: string, status: BookingStatus) => void;
}

export function BookingRow({ booking, isCustomer, highlighted = false, onStatusUpdate }: BookingRowProps) {
  const [expanded, setExpanded] = useState(highlighted);
  const [enlargedImage, setEnlargedImage] = useState<string | null>(null);
  const { t } = useLanguage();

  // If a second notification arrives and flips `highlighted`, re-expand so the
  // fresh target is immediately readable. Mirrors the pattern in JobRequestRow.
  useEffect(() => {
    if (highlighted) setExpanded(true);
  }, [highlighted]);

  const otherPartyName = isCustomer ? booking.craftsmanName : booking.customerName;
  const otherPartyPhone = isCustomer ? booking.craftsmanPhone : booking.customerPhone;
  const otherPartyWhatsApp = isCustomer ? booking.craftsmanWhatsApp : booking.customerWhatsApp;

  const hasDetails = booking.address || booking.contactPhone || (booking.imageUrls && booking.imageUrls.length > 0) || booking.description;

  return (
    <div className="flex flex-col gap-2" id={`booking-${booking.id}`}>
      <div
        className={`bg-white dark:bg-stone-800/80 border rounded-[12px] p-3.5 cursor-pointer transition-all duration-200 hover:shadow-sm ${
          highlighted
            ? 'border-amber-500 ring-2 ring-amber-500/25'
            : 'border-[#e8e2d6] dark:border-stone-700/50'
        }`}
        // L10 a11y: it's functionally a toggle, so advertise that to screen
        // readers and let keyboard users activate it with Enter/Space.
        role="button"
        tabIndex={0}
        aria-expanded={expanded}
        onClick={() => setExpanded((prev) => !prev)}
        onKeyDown={(e) => {
          if (e.key === 'Enter' || e.key === ' ') {
            e.preventDefault();
            setExpanded((prev) => !prev);
          }
        }}
      >
        <div className="flex flex-col sm:flex-row sm:items-center gap-3">
          <div className="flex items-center gap-3 flex-1 min-w-0">
            <TradeIcon trade={booking.tradeType} size="sm" />
            <div className="min-w-0">
              <p className="text-stone-900 dark:text-stone-100 text-sm font-medium truncate">
                {otherPartyName}
              </p>
              <div className="flex items-center gap-2 text-xs text-stone-500">
                <span>{t(`trades.${TRADE_KEYS[booking.tradeType]}`)}</span>
                {otherPartyPhone && (
                  <a href={`tel:${otherPartyPhone}`} className="text-amber-600 hover:text-amber-700 flex items-center gap-0.5" onClick={(e) => e.stopPropagation()}>
                    <Phone className="w-3 h-3" /> {otherPartyPhone}
                  </a>
                )}
              </div>
            </div>
          </div>

          <div className="flex-1 min-w-0">
            <p className="text-stone-500 text-sm truncate">{booking.description}</p>
            <div className="flex items-center gap-3 text-xs text-stone-400">
              <span>{formatDateTime(booking.preferredDate)}</span>
              {!isCustomer && booking.address && (
                <span className="flex items-center gap-0.5 truncate"><MapPin className="w-3 h-3" /> {booking.address}</span>
              )}
            </div>
          </div>

          <div className="flex items-center gap-2 shrink-0">
            <StatusBadge status={booking.status} type="booking" />

            {!isCustomer && booking.status === BookingStatus.Pending && onStatusUpdate && (
              <div className="flex gap-1.5" onClick={(e) => e.stopPropagation()}>
                <button
                  className="px-3 py-1.5 bg-green-50 text-green-600 rounded-lg text-xs font-semibold hover:bg-green-100 transition-all"
                  onClick={() => onStatusUpdate(booking.id, BookingStatus.Accepted)}
                >
                  {t('dashboard.acceptBooking')}
                </button>
                <button
                  className="px-3 py-1.5 bg-red-50 text-red-600 rounded-lg text-xs font-semibold hover:bg-red-100 transition-all"
                  onClick={() => onStatusUpdate(booking.id, BookingStatus.Rejected)}
                >
                  {t('dashboard.rejectBooking')}
                </button>
              </div>
            )}

            {otherPartyWhatsApp && (
              <a
                href={otherPartyWhatsApp}
                target="_blank"
                rel="noopener noreferrer"
                className="px-3 py-1 bg-green-50 text-green-600 rounded-lg text-xs font-medium hover:bg-green-100 transition-colors"
                onClick={(e) => e.stopPropagation()}
              >
                WhatsApp
              </a>
            )}

            {booking.status === BookingStatus.Completed && (
              <span className="text-amber-600 text-xs font-medium cursor-pointer hover:text-amber-700 transition-colors">
                {t('dashboard.rateBooking')}
              </span>
            )}

            {hasDetails && (
              <ChevronDown className={`w-4 h-4 text-stone-400 transition-transform duration-200 ${expanded ? 'rotate-180' : ''}`} />
            )}
          </div>
        </div>
      </div>

      {expanded && hasDetails && (
        <div className="pl-6">
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4 flex flex-col gap-3">
            <p className="text-stone-700 text-sm">{booking.description}</p>

            {!isCustomer && (
              <div className="flex flex-col gap-1.5">
                {booking.customerWhatsApp && (
                  <a href={booking.customerWhatsApp} target="_blank" rel="noopener noreferrer" className="text-green-600 text-sm hover:underline">
                    WhatsApp
                  </a>
                )}
                {booking.contactPhone && (
                  <p className="text-stone-600 text-sm flex items-center gap-1.5">
                    <Phone className="w-3.5 h-3.5" /> {booking.contactPhone}
                  </p>
                )}
              </div>
            )}

            {booking.address && (
              <div className="flex flex-col gap-2">
                <p className="text-stone-600 text-sm flex items-center gap-1.5">
                  <MapPin className="w-3.5 h-3.5" /> {booking.address}
                </p>
                <AddressMap address={booking.address} />
              </div>
            )}

            {booking.imageUrls && booking.imageUrls.length > 0 && (
              <div>
                <p className="text-stone-400 text-xs mb-2">{t('common.photos')}:</p>
                <div className="flex flex-wrap gap-2">
                  {booking.imageUrls.map((url, i) => (
                    <img
                      key={i}
                      src={imageUrl(url)}
                      alt={`booking-photo-${i}`}
                      className="w-20 h-20 object-cover rounded-lg border border-[#e8e2d6] cursor-pointer hover:border-amber-500 transition-colors"
                      onClick={() => setEnlargedImage(url)}
                    />
                  ))}
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {enlargedImage && (
        <div
          className="fixed inset-0 bg-black/80 z-50 flex items-center justify-center p-4"
          onClick={() => setEnlargedImage(null)}
        >
          <img
            src={enlargedImage ? imageUrl(enlargedImage) : ''}
            alt="enlarged"
            className="max-w-full max-h-[90vh] rounded-xl object-contain"
          />
        </div>
      )}
    </div>
  );
}
