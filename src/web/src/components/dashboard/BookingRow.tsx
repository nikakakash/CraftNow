'use client';

import { useState } from 'react';
import { BookingDto, BookingStatus } from '@/lib/types';
import { TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { formatDate, imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { Button } from '@/components/ui/Button';
import { AddressMap } from '@/components/ui/AddressMap';

interface BookingRowProps {
  booking: BookingDto;
  isCustomer: boolean;
  onStatusUpdate?: (id: string, status: BookingStatus) => void;
}

export function BookingRow({ booking, isCustomer, onStatusUpdate }: BookingRowProps) {
  const [expanded, setExpanded] = useState(false);
  const [enlargedImage, setEnlargedImage] = useState<string | null>(null);
  const { t } = useLanguage();

  const otherPartyName = isCustomer ? booking.craftsmanName : booking.customerName;
  const otherPartyPhone = isCustomer ? booking.craftsmanPhone : booking.customerPhone;
  const otherPartyWhatsApp = isCustomer ? booking.craftsmanWhatsApp : booking.customerWhatsApp;

  const hasDetails = booking.address || booking.contactPhone || (booking.imageUrls && booking.imageUrls.length > 0) || booking.description;

  return (
    <div className="flex flex-col gap-2">
      <GlassCard
        className="p-4 cursor-pointer"
        onClick={() => setExpanded((prev) => !prev)}
      >
        <div className="flex flex-col sm:flex-row sm:items-center gap-3">
          {/* Left: Trade icon + other party */}
          <div className="flex items-center gap-3 flex-1 min-w-0">
            <span className="text-lg shrink-0">
              {TRADE_ICONS[booking.tradeType]}
            </span>
            <div className="min-w-0">
              <p className="text-white text-sm font-medium truncate">
                {otherPartyName}
              </p>
              <div className="flex items-center gap-2 text-xs text-slate-500">
                <span>{t(`trades.${TRADE_KEYS[booking.tradeType]}`)}</span>
                {otherPartyPhone && (
                  <a href={`tel:${otherPartyPhone}`} className="text-amber-400/80 hover:text-amber-400" onClick={(e) => e.stopPropagation()}>
                    📞 {otherPartyPhone}
                  </a>
                )}
              </div>
            </div>
          </div>

          {/* Center: Description + date + phone */}
          <div className="flex-1 min-w-0">
            <p className="text-slate-400 text-sm truncate">{booking.description}</p>
            <div className="flex items-center gap-3 text-xs text-slate-500">
              <span>{formatDate(booking.preferredDate)}</span>
              {!isCustomer && booking.contactPhone && (
                <span className="text-slate-400">📱 {booking.contactPhone}</span>
              )}
              {!isCustomer && booking.address && (
                <span className="text-slate-400 truncate">📍 {booking.address}</span>
              )}
            </div>
          </div>

          {/* Right: Status + actions */}
          <div className="flex items-center gap-2 shrink-0">
            <StatusBadge status={booking.status} type="booking" />

            {/* Craftsman can accept/reject pending bookings */}
            {!isCustomer && booking.status === BookingStatus.Pending && onStatusUpdate && (
              <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
                <button
                  className="px-3 py-1.5 bg-emerald-500/20 text-emerald-400 border border-emerald-500/40 rounded-lg text-xs font-semibold hover:bg-emerald-500/30 transition-all"
                  onClick={() => onStatusUpdate(booking.id, BookingStatus.Accepted)}
                >
                  ✓ {t('dashboard.acceptBooking')}
                </button>
                <button
                  className="px-3 py-1.5 bg-red-500/20 text-red-400 border border-red-500/40 rounded-lg text-xs font-semibold hover:bg-red-500/30 transition-all"
                  onClick={() => onStatusUpdate(booking.id, BookingStatus.Rejected)}
                >
                  ✕ {t('dashboard.rejectBooking')}
                </button>
              </div>
            )}

            {/* WhatsApp the other party */}
            {otherPartyWhatsApp && (
              <a
                href={otherPartyWhatsApp}
                target="_blank"
                rel="noopener noreferrer"
                className="px-3 py-1 bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 rounded-lg text-xs font-medium hover:bg-emerald-500/30 transition-colors"
                onClick={(e) => e.stopPropagation()}
              >
                WhatsApp
              </a>
            )}

            {/* Completed bookings can be reviewed */}
            {booking.status === BookingStatus.Completed && (
              <span className="text-amber-400 text-xs font-medium cursor-pointer hover:text-amber-300 transition-colors">
                {t('dashboard.rateBooking')}
              </span>
            )}

            {/* Expand chevron */}
            {hasDetails && (
              <svg
                xmlns="http://www.w3.org/2000/svg"
                className={`w-4 h-4 text-slate-400 transition-transform duration-200 ${
                  expanded ? 'rotate-180' : ''
                }`}
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={2}
                  d="M19 9l-7 7-7-7"
                />
              </svg>
            )}
          </div>
        </div>
      </GlassCard>

      {/* Expanded details */}
      {expanded && hasDetails && (
        <div className="pl-6">
          <GlassCard className="p-4 flex flex-col gap-3">
            {/* Full description */}
            <p className="text-slate-300 text-sm">{booking.description}</p>

            {/* Customer info for craftsman */}
            {!isCustomer && (
              <div className="flex flex-col gap-1.5">
                {booking.customerWhatsApp && (
                  <a
                    href={booking.customerWhatsApp}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-emerald-400 text-sm hover:underline flex items-center gap-1.5"
                  >
                    <span>💬</span> WhatsApp
                  </a>
                )}
                {booking.contactPhone && (
                  <p className="text-slate-300 text-sm flex items-center gap-1.5">
                    <span>📱</span> {booking.contactPhone}
                  </p>
                )}
              </div>
            )}

            {/* Address */}
            {booking.address && (
              <div className="flex flex-col gap-2">
                <p className="text-slate-300 text-sm flex items-center gap-1.5">
                  <span>📍</span> {booking.address}
                </p>
                <AddressMap address={booking.address} />
              </div>
            )}

            {/* Photos */}
            {booking.imageUrls && booking.imageUrls.length > 0 && (
              <div>
                <p className="text-slate-400 text-xs mb-2">{t('common.photos')}:</p>
                <div className="flex flex-wrap gap-2">
                  {booking.imageUrls.map((url, i) => (
                    <img
                      key={i}
                      src={imageUrl(url)}
                      alt={`booking-photo-${i}`}
                      className="w-20 h-20 object-cover rounded-lg border border-white/10 cursor-pointer hover:border-amber-500/50 transition-colors"
                      onClick={() => setEnlargedImage(url)}
                    />
                  ))}
                </div>
              </div>
            )}
          </GlassCard>
        </div>
      )}

      {/* Enlarged image overlay */}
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
