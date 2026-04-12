'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { CraftsmanProfile } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { getInitials, imageUrl } from '@/lib/utils';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { StarRating } from '@/components/ui/StarRating';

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

  return (
    <GlassCard
      hover
      className="p-5 cursor-pointer relative"
      onClick={() => router.push(`/craftsmen/${craftsman.id}`)}
    >
      {user && (
        <button
          type="button"
          onClick={handleFavoriteToggle}
          className={`absolute top-3 right-3 z-10 w-8 h-8 flex items-center justify-center rounded-full transition-all duration-300 ${
            favorited
              ? 'bg-red-500/20'
              : 'bg-navy-700/50 hover:bg-navy-600/50'
          } ${animating ? 'scale-125' : 'scale-100'}`}
          aria-label={favorited ? 'Remove from favorites' : 'Add to favorites'}
        >
          <svg
            xmlns="http://www.w3.org/2000/svg"
            className={`w-4 h-4 transition-colors duration-300 ${
              favorited ? 'text-red-500' : 'text-slate-400'
            }`}
            fill={favorited ? 'currentColor' : 'none'}
            viewBox="0 0 24 24"
            stroke="currentColor"
            strokeWidth={2}
          >
            <path
              strokeLinecap="round"
              strokeLinejoin="round"
              d="M21 8.25c0-2.485-2.099-4.5-4.688-4.5-1.935 0-3.597 1.126-4.312 2.733-.715-1.607-2.377-2.733-4.313-2.733C5.1 3.75 3 5.765 3 8.25c0 7.22 9 12 9 12s9-4.78 9-12z"
            />
          </svg>
        </button>
      )}

      <div className="flex items-center gap-3 mb-3">
        {craftsman.profilePhotoUrl ? (
          // eslint-disable-next-line @next/next/no-img-element
          <img
            src={imageUrl(craftsman.profilePhotoUrl)}
            alt={craftsman.fullName}
            className="w-14 h-14 rounded-full object-cover shrink-0"
          />
        ) : (
          <div className="w-12 h-12 rounded-full bg-gradient-to-br from-amber-500 to-red-500 flex items-center justify-center text-navy-900 font-bold text-sm shrink-0">
            {getInitials(craftsman.fullName)}
          </div>
        )}
        <div className="flex-1 min-w-0">
          <div className="flex items-center gap-2">
            <h3 className="text-white font-semibold text-sm truncate">
              {craftsman.fullName}
            </h3>
            <span
              className={`w-2 h-2 rounded-full shrink-0 ${
                craftsman.isAvailable ? 'bg-emerald-400' : 'bg-red-400'
              }`}
            />
          </div>
          <p className="text-slate-500 text-xs">{craftsman.city}</p>
        </div>
      </div>

      <div className="flex flex-wrap gap-1.5 mb-3">
        {craftsman.trades.map((trade) => (
          <span
            key={trade}
            className="px-2 py-0.5 bg-navy-700/50 border border-white/5 rounded-md text-xs text-slate-400"
          >
            {t(`trades.${TRADE_KEYS[trade]}`)}
          </span>
        ))}
      </div>

      <div className="flex items-center justify-between">
        <div className="flex items-center gap-2">
          {craftsman.averageRating > 0 && (
            <span className="text-amber-400 text-sm font-bold">{craftsman.averageRating.toFixed(1)}</span>
          )}
          <StarRating rating={craftsman.averageRating} />
          <span className="text-slate-500 text-xs">
            {t('craftsmen.reviews')} ({craftsman.reviewCount})
          </span>
        </div>
        {craftsman.whatsAppLink && (
          <a
            href={craftsman.whatsAppLink}
            target="_blank"
            rel="noopener noreferrer"
            onClick={(e) => e.stopPropagation()}
            className="px-3 py-1 bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 rounded-lg text-xs font-medium hover:bg-emerald-500/30 transition-colors"
          >
            WhatsApp
          </a>
        )}
      </div>
    </GlassCard>
  );
}
