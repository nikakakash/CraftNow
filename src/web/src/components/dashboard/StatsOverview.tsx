'use client';

import { useLanguage } from '@/lib/i18n';
import { formatGEL } from '@/lib/utils';
import { StarRating } from '@/components/ui/StarRating';
import { ClipboardList, CheckCircle, DollarSign, Star } from 'lucide-react';

export interface CraftsmanStatsData {
  totalOrders: number;
  completedOrders: number;
  activeOrders: number;
  pendingOrders: number;
  rejectedOrders: number;
  totalBidsPlaced: number;
  acceptedBids: number;
  pendingBids: number;
  rejectedBids: number;
  totalEarnings: number;
  averageRating: number;
  acceptanceRate: number;
}

interface StatsOverviewProps {
  stats: CraftsmanStatsData;
  loading?: boolean;
}

export function StatsOverview({ stats, loading }: StatsOverviewProps) {
  const { t } = useLanguage();

  if (loading) {
    return (
      <div className="grid grid-cols-2 md:grid-cols-4 gap-3 mb-6">
        {[1, 2, 3, 4].map((i) => (
          <div key={i} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] h-28 animate-pulse" />
        ))}
      </div>
    );
  }

  const cards = [
    {
      icon: ClipboardList,
      iconBg: 'bg-blue-100',
      iconColor: 'text-blue-600',
      value: stats.totalOrders.toString(),
      label: t('stats.totalOrders'),
      sub: `+${stats.activeOrders} ${t('stats.active')}`,
      subColor: 'text-green-600',
    },
    {
      icon: CheckCircle,
      iconBg: 'bg-green-100',
      iconColor: 'text-green-600',
      value: stats.completedOrders.toString(),
      label: t('stats.completedJobs'),
      sub: `${stats.totalOrders > 0 ? Math.round((stats.completedOrders / stats.totalOrders) * 100) : 0}% ${t('stats.completed')}`,
      subColor: 'text-stone-500',
    },
    {
      icon: DollarSign,
      iconBg: 'bg-amber-100',
      iconColor: 'text-amber-600',
      value: formatGEL(stats.totalEarnings),
      label: t('stats.earnings'),
      sub: `${stats.acceptedBids} ${t('stats.deals')}`,
      subColor: 'text-green-600',
    },
    {
      icon: Star,
      iconBg: 'bg-amber-100',
      iconColor: 'text-amber-500',
      value: stats.averageRating > 0 ? stats.averageRating.toFixed(1) : '—',
      label: t('stats.rating'),
      sub: '',
      subColor: 'text-stone-500',
      showStars: true,
    },
  ];

  return (
    <div className="mb-6 animate-fade-in">
      <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
        {cards.map((card, i) => {
          const Icon = card.icon;
          return (
            <div
              key={i}
              className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-4"
            >
              <div className="flex items-center justify-between mb-2">
                <span className="text-xs text-stone-500 font-medium">{card.label}</span>
                <div className={`w-7 h-7 ${card.iconBg} rounded-lg flex items-center justify-center`}>
                  <Icon className={`w-3.5 h-3.5 ${card.iconColor}`} />
                </div>
              </div>
              <div className="text-2xl font-extrabold text-stone-900 dark:text-stone-100">{card.value}</div>
              {card.showStars && stats.averageRating > 0 && (
                <div className="mt-1">
                  <StarRating rating={stats.averageRating} size="sm" />
                </div>
              )}
              {card.sub && (
                <div className={`text-xs mt-0.5 ${card.subColor}`}>{card.sub}</div>
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}
