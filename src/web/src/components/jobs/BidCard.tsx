'use client';

import { BidDto, BidStatus } from '@/lib/types';
import { formatGEL, formatDateTime } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { StarRating } from '@/components/ui/StarRating';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { Button } from '@/components/ui/Button';
import { Phone, Calendar } from 'lucide-react';

interface BidCardProps {
  bid: BidDto;
  isJobOwner: boolean;
  onAccept?: (bidId: string) => void;
}

export function BidCard({ bid, isJobOwner, onAccept }: BidCardProps) {
  const { t } = useLanguage();
  return (
    <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4">
      {/* Craftsman info + rating */}
      <div className="flex items-center justify-between mb-2">
        <div className="flex items-center gap-2">
          <span className="text-stone-900 dark:text-stone-100 text-sm font-medium">{bid.craftsmanName}</span>
          <StarRating rating={bid.craftsmanRating} size="sm" />
        </div>
        <StatusBadge status={bid.status} type="bid" />
      </div>

      {/* Craftsman phone */}
      {bid.craftsmanPhone && (
        <a href={`tel:${bid.craftsmanPhone}`} className="text-stone-500 text-xs hover:text-amber-600 transition-colors mb-2 inline-flex items-center gap-1">
          <Phone className="w-3 h-3" /> {bid.craftsmanPhone}
        </a>
      )}

      {/* Price */}
      <p className="text-amber-600 dark:text-amber-400 text-lg font-bold mb-2">
        {formatGEL(bid.price)}
      </p>

      {/* Proposed date */}
      {bid.proposedDate && (
        <p className="text-stone-500 text-xs mb-2 flex items-center gap-1">
          <Calendar className="w-3 h-3" /> {formatDateTime(bid.proposedDate)}
        </p>
      )}

      {/* Message */}
      <p className="text-stone-500 text-sm mb-3">{bid.message}</p>

      {/* Actions */}
      <div className="flex items-center gap-2">
        {isJobOwner && bid.status === BidStatus.Pending && onAccept && (
          <Button
            variant="primary"
            size="sm"
            onClick={() => onAccept(bid.id)}
          >
            {t('bids.accept')}
          </Button>
        )}
        {bid.craftsmanWhatsApp && (
          <a
            href={bid.craftsmanWhatsApp}
            target="_blank"
            rel="noopener noreferrer"
            className="px-3 py-1 bg-green-50 text-green-600 rounded-lg text-xs font-medium hover:bg-green-100 transition-colors"
          >
            WhatsApp
          </a>
        )}
      </div>
    </div>
  );
}
