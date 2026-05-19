'use client';

import { useEffect, useState } from 'react';
import { BookingDto, BookingStatus } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { formatDateTime, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { AddressMap } from '@/components/ui/AddressMap';
import { ChevronDown, Phone, MapPin, Calendar } from 'lucide-react';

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

  useEffect(() => {
    if (highlighted) setExpanded(true);
  }, [highlighted]);

  const otherPartyName = isCustomer ? booking.craftsmanName : booking.customerName;
  const otherPartyPhone = isCustomer ? booking.craftsmanPhone : booking.customerPhone;
  const otherPartyWhatsApp = isCustomer ? booking.craftsmanWhatsApp : booking.customerWhatsApp;

  const hasExpandContent = booking.address || (booking.imageUrls && booking.imageUrls.length > 0);
  const isPending = booking.status === BookingStatus.Pending;

  // ── Craftsman view: card-style layout with all info visible ──────────
  if (!isCustomer) {
    return (
      <div className="flex flex-col gap-2" id={`booking-${booking.id}`}>
        <div
          className={`bg-white dark:bg-stone-800/80 border rounded-[12px] p-4 sm:p-5 transition-all duration-200 ${
            highlighted
              ? 'border-amber-500 ring-2 ring-amber-500/25'
              : 'border-[#e8e2d6] dark:border-stone-700/50'
          }`}
        >
          {/* Row 1: Trade icon + Customer name + Status + Chevron */}
          <div
            className="flex items-center gap-3 cursor-pointer"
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
            <TradeIcon trade={booking.tradeType} size="sm" />
            <div className="flex-1 min-w-0">
              <p className="text-stone-900 dark:text-stone-100 text-base font-semibold truncate">
                {otherPartyName}
              </p>
              <p className="text-stone-500 dark:text-stone-400 text-xs">
                {t(`trades.${TRADE_KEYS[booking.tradeType]}`)}
              </p>
            </div>
            <div className="flex items-center gap-2 shrink-0">
              <StatusBadge status={booking.status} type="booking" />
              {hasExpandContent && (
                <ChevronDown className={`w-4 h-4 text-stone-400 transition-transform duration-200 ${expanded ? 'rotate-180' : ''}`} />
              )}
            </div>
          </div>

          {/* Row 2: Contact info — phone, WhatsApp */}
          <div className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-1.5">
            {otherPartyPhone && (
              <a
                href={`tel:${otherPartyPhone}`}
                className="inline-flex items-center gap-1.5 text-sm font-medium text-amber-600 dark:text-amber-400 hover:text-amber-700 dark:hover:text-amber-300 transition-colors"
                onClick={(e) => e.stopPropagation()}
              >
                <Phone className="w-4 h-4" />
                {otherPartyPhone}
              </a>
            )}
            {booking.contactPhone && booking.contactPhone !== otherPartyPhone && (
              <a
                href={`tel:${booking.contactPhone}`}
                className="inline-flex items-center gap-1.5 text-sm text-stone-600 dark:text-stone-400 hover:text-amber-600 transition-colors"
                onClick={(e) => e.stopPropagation()}
              >
                <Phone className="w-3.5 h-3.5" />
                {booking.contactPhone}
                <span className="text-xs opacity-60">({t('dashboard.contactPhone')})</span>
              </a>
            )}
            {otherPartyWhatsApp && (
              <a
                href={otherPartyWhatsApp}
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex items-center gap-1 px-2.5 py-0.5 bg-green-50 dark:bg-green-900/30 text-green-600 dark:text-green-400 rounded-full text-xs font-medium hover:bg-green-100 dark:hover:bg-green-900/50 transition-colors"
                onClick={(e) => e.stopPropagation()}
              >
                WhatsApp
              </a>
            )}
          </div>

          {/* Row 3: Address + Date */}
          <div className="mt-2.5 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-stone-500 dark:text-stone-400">
            {booking.address && (
              <span className="inline-flex items-center gap-1">
                <MapPin className="w-3.5 h-3.5 shrink-0" />
                <span className="truncate max-w-[300px]">{booking.address}</span>
              </span>
            )}
            <span className="inline-flex items-center gap-1">
              <Calendar className="w-3.5 h-3.5 shrink-0" />
              {formatDateTime(booking.preferredDate)}
            </span>
          </div>

          {/* Row 4: Description — up to 3 lines */}
          {booking.description && (
            <p className="mt-3 text-sm text-stone-700 dark:text-stone-300 leading-relaxed line-clamp-3">
              {booking.description}
            </p>
          )}

          {/* Row 5: Action buttons for Pending */}
          {isPending && onStatusUpdate && (
            <div className="mt-4 flex items-center gap-2">
              <button
                className="px-4 py-2 bg-green-50 dark:bg-green-900/30 text-green-700 dark:text-green-400 rounded-lg text-sm font-semibold hover:bg-green-100 dark:hover:bg-green-900/50 transition-all"
                onClick={() => onStatusUpdate(booking.id, BookingStatus.Accepted)}
              >
                {t('dashboard.acceptBooking')}
              </button>
              <button
                className="px-4 py-2 bg-red-50 dark:bg-red-900/30 text-red-600 dark:text-red-400 rounded-lg text-sm font-semibold hover:bg-red-100 dark:hover:bg-red-900/50 transition-all"
                onClick={() => onStatusUpdate(booking.id, BookingStatus.Rejected)}
              >
                {t('dashboard.rejectBooking')}
              </button>
            </div>
          )}
        </div>

        {/* Expanded: map + photos */}
        {expanded && hasExpandContent && (
          <div className="pl-6">
            <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4 flex flex-col gap-3">
              {booking.address && (
                <div className="flex flex-col gap-2">
                  <p className="text-stone-600 dark:text-stone-400 text-sm flex items-center gap-1.5">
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

  // ── Customer view: streamlined layout ───────────────────────────────
  const hasDetails = booking.address || booking.contactPhone || (booking.imageUrls && booking.imageUrls.length > 0) || booking.description;

  return (
    <div className="flex flex-col gap-2" id={`booking-${booking.id}`}>
      <div
        className={`bg-white dark:bg-stone-800/80 border rounded-[12px] p-3.5 cursor-pointer transition-all duration-200 hover:shadow-sm ${
          highlighted
            ? 'border-amber-500 ring-2 ring-amber-500/25'
            : 'border-[#e8e2d6] dark:border-stone-700/50'
        }`}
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
            <p className="text-stone-600 dark:text-stone-400 text-sm line-clamp-2">{booking.description}</p>
            <div className="flex items-center gap-3 text-xs text-stone-400 mt-0.5">
              <span className="inline-flex items-center gap-1">
                <Calendar className="w-3 h-3" />
                {formatDateTime(booking.preferredDate)}
              </span>
              {booking.address && (
                <span className="flex items-center gap-0.5 truncate"><MapPin className="w-3 h-3" /> {booking.address}</span>
              )}
            </div>
          </div>

          <div className="flex items-center gap-2 shrink-0">
            <StatusBadge status={booking.status} type="booking" />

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
            <p className="text-stone-700 dark:text-stone-300 text-sm">{booking.description}</p>

            {booking.contactPhone && (
              <p className="text-stone-600 text-sm flex items-center gap-1.5">
                <Phone className="w-3.5 h-3.5" /> {booking.contactPhone}
              </p>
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
