'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { CraftsmanProfile } from '@/lib/types';
import { TRADE_KEYS, TRADE_BANNER_COLORS } from '@/lib/constants';
import { getInitials, imageUrl } from '@/lib/utils';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { StarRating } from '@/components/ui/StarRating';
import { Heart, CheckCircle, Phone } from 'lucide-react';

interface CraftsmanCardProps {
  craftsman: CraftsmanProfile;
}

export function CraftsmanCard({ craftsman }: CraftsmanCardProps) {
  const router = useRouter();
  const { user } = useAuth();
  const { t } = useLanguage();
  const [favorited, setFavorited] = useState(false);
  const [animating, setAnimating] = useState(false);

  const handleFavoriteToggle = async (e: React.MouseEvent) => {
    e.stopPropagation();
    if (!user) return;

    setAnimating(true);
    setFavorited((prev) => !prev);
    setTimeout(() => setAnimating(false), 300);

    try {
      const result = await api.favorites.toggle(craftsman.id);
      setFavorited(result.isFavorited);
    } catch {
      setFavorited((prev) => !prev);
    }
  };

  const bannerGradient = craftsman.trades[0] ? TRADE_BANNER_COLORS[craftsman.trades[0]] : 'from-stone-100 to-stone-200';

  return (
    <div
      className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[14px] overflow-hidden shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none transition-all duration-200 hover:shadow-md hover:-translate-y-[1px] cursor-pointer"
      onClick={() => router.push(`/craftsmen/${craftsman.id}`)}
    >
      {/* Banner */}
      <div className={`h-10 bg-gradient-to-br ${bannerGradient} relative`}>
        {user && (
          <button
            type="button"
            onClick={handleFavoriteToggle}
            className={`absolute top-1.5 right-2 z-10 transition-all duration-200 ${animating ? 'scale-125' : 'scale-100'}`}
            aria-label={favorited ? 'Remove from favorites' : 'Add to favorites'}
          >
            <Heart
              className={`w-4 h-4 ${favorited ? 'text-red-500 fill-red-500' : 'text-stone-400'}`}
            />
          </button>
        )}
      </div>

      {/* Content */}
      <div className="px-3.5 pb-3.5 -mt-4">
        <div className="flex items-end gap-2.5">
          {craftsman.profilePhotoUrl ? (
            <img
              src={imageUrl(craftsman.profilePhotoUrl)}
              alt={craftsman.fullName}
              className="w-10 h-10 rounded-full object-cover border-[3px] border-white shrink-0"
            />
          ) : (
            <div
              className="w-10 h-10 rounded-full bg-amber-500 border-[3px] border-white flex items-center justify-center text-stone-900 font-bold text-xs shrink-0"
              role="img"
              aria-label={craftsman.fullName}
            >
              {getInitials(craftsman.fullName)}
            </div>
          )}
          <div className="pt-5 min-w-0">
            <div className="flex items-center gap-1.5">
              <h3 className="text-sm font-semibold text-stone-900 dark:text-stone-100 truncate">
                {craftsman.fullName}
              </h3>
              {craftsman.isVerified && (
                <CheckCircle className="w-3.5 h-3.5 text-blue-600 shrink-0" />
              )}
              <span
                className={`w-1.5 h-1.5 rounded-full shrink-0 ${
                  craftsman.isAvailable ? 'bg-green-500' : 'bg-red-400'
                }`}
              />
            </div>
            <p className="text-xs text-stone-500 dark:text-stone-400">
              {craftsman.trades.map((trade) => t(`trades.${TRADE_KEYS[trade]}`)).join(', ')}
              {craftsman.city && ` · ${craftsman.city}`}
            </p>
          </div>
        </div>

        {/* Rating + price */}
        <div className="flex items-center gap-1.5 mt-2">
          {craftsman.averageRating > 0 && (
            <>
              <StarRating rating={craftsman.averageRating} size="sm" />
              <span className="text-xs font-semibold text-stone-900 dark:text-stone-100">{craftsman.averageRating.toFixed(1)}</span>
              <span className="text-xs text-stone-400 dark:text-stone-500">({craftsman.reviewCount})</span>
            </>
          )}
        </div>

        {/* Actions */}
        <div className="flex gap-1.5 mt-2.5">
          <button className="flex-1 bg-stone-900 text-white py-1.5 rounded-lg text-xs font-semibold hover:bg-stone-800 transition-colors">
            {t('craftsmen.viewProfile')}
          </button>
          {craftsman.whatsAppLink && (
            <a
              href={craftsman.whatsAppLink}
              target="_blank"
              rel="noopener noreferrer"
              onClick={(e) => e.stopPropagation()}
              className="bg-[#F5F0E8] dark:bg-stone-800 px-2.5 py-1.5 rounded-lg flex items-center hover:bg-stone-200 dark:hover:bg-stone-700 transition-colors"
            >
              <Phone className="w-3.5 h-3.5 text-stone-700" />
            </a>
          )}
        </div>
      </div>
    </div>
  );
}
