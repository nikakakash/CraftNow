'use client';

import { BidDto, BidStatus } from '@/lib/types';
import { formatGEL, formatDate } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { StarRating } from '@/components/ui/StarRating';
import { StatusBadge } from '@/components/ui/StatusBadge';
import { Button } from '@/components/ui/Button';

interface BidCardProps {
  bid: BidDto;
  isJobOwner: boolean;
  onAccept?: (bidId: string) => void;
}

export function BidCard({ bid, isJobOwner, onAccept }: BidCardProps) {
  const { t } = useLanguage();
  return (
    <GlassCard className="p-4">
      {/* Craftsman info + rating */}
      <div className="flex items-center justify-between mb-2">
        <div className="flex items-center gap-2">
          <span className="text-white text-sm font-medium">{bid.craftsmanName}</span>
          <StarRating rating={bid.craftsmanRating} />
        </div>
        <StatusBadge status={bid.status} type="bid" />
      </div>

      {/* Craftsman phone */}
      {bid.craftsmanPhone && (
        <a href={`tel:${bid.craftsmanPhone}`} className="text-slate-400 text-xs hover:text-amber-400 transition-colors mb-2 inline-flex items-center gap-1">
          📞 {bid.craftsmanPhone}
        </a>
      )}

      {/* Price */}
      <p className="text-amber-400 text-lg font-bold mb-2">
        {formatGEL(bid.price)}
      </p>

      {/* Proposed date */}
      {bid.proposedDate && (
        <p className="text-slate-400 text-xs mb-2 flex items-center gap-1">
          📅 {formatDate(bid.proposedDate)}
        </p>
      )}

      {/* Message */}
      <p className="text-slate-400 text-sm mb-3">{bid.message}</p>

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
            className="px-3 py-1 bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 rounded-lg text-xs font-medium hover:bg-emerald-500/30 transition-colors"
          >
            WhatsApp
          </a>
        )}
      </div>
    </GlassCard>
  );
}
