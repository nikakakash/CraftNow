'use client';

import { useLanguage } from '@/lib/i18n';
import { formatGEL } from '@/lib/utils';
import { GlassCard } from '@/components/ui/GlassCard';
import { StarRating } from '@/components/ui/StarRating';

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
      <div className="grid grid-cols-2 md:grid-cols-5 gap-4 mb-8">
        {[1, 2, 3, 4, 5].map((i) => (
          <div key={i} className="glass rounded-2xl h-28 animate-pulse" />
        ))}
      </div>
    );
  }

  const mainCards = [
    {
      icon: '📦',
      value: stats.totalOrders.toString(),
      label: t('stats.totalOrders'),
      sub: `${stats.completedOrders} ${t('stats.completed')}`,
      color: 'text-blue-400',
      borderColor: 'border-blue-500/20',
    },
    {
      icon: '✅',
      value: stats.completedOrders.toString(),
      label: t('stats.completedJobs'),
      sub: `${stats.activeOrders} ${t('stats.active')}`,
      color: 'text-emerald-400',
      borderColor: 'border-emerald-500/20',
    },
    {
      icon: '💰',
      value: formatGEL(stats.totalEarnings),
      label: t('stats.earnings'),
      sub: `${stats.acceptedBids} ${t('stats.deals')}`,
      color: 'text-amber-400',
      borderColor: 'border-amber-500/20',
    },
    {
      icon: '⭐',
      value: stats.averageRating > 0 ? stats.averageRating.toFixed(1) : '—',
      label: t('stats.rating'),
      sub: '',
      color: 'text-yellow-400',
      borderColor: 'border-yellow-500/20',
      showStars: true,
    },
    {
      icon: '📊',
      value: stats.totalBidsPlaced > 0 ? `${stats.acceptanceRate}%` : '—',
      label: t('stats.acceptanceRate'),
      sub: `${stats.acceptedBids}/${stats.totalBidsPlaced}`,
      color: stats.acceptanceRate >= 50 ? 'text-emerald-400' : stats.acceptanceRate >= 25 ? 'text-amber-400' : 'text-red-400',
      borderColor: stats.acceptanceRate >= 50 ? 'border-emerald-500/20' : stats.acceptanceRate >= 25 ? 'border-amber-500/20' : 'border-red-500/20',
    },
  ];

  const secondaryStats = [
    { label: t('stats.active'), value: stats.activeOrders, icon: '🔄', color: 'text-blue-400' },
    { label: t('stats.pending'), value: stats.pendingOrders + stats.pendingBids, icon: '⏳', color: 'text-amber-400' },
    { label: t('stats.rejected'), value: stats.rejectedOrders + stats.rejectedBids, icon: '❌', color: 'text-red-400' },
    { label: t('stats.totalBids'), value: stats.totalBidsPlaced, icon: '📝', color: 'text-slate-300' },
  ];

  return (
    <div className="mb-8 animate-fade-in">
      {/* Main stat cards */}
      <div className="grid grid-cols-2 md:grid-cols-5 gap-4 mb-4">
        {mainCards.map((card, i) => (
          <div
            key={i}
            className={`glass p-4 border-l-2 ${card.borderColor} animate-slide-up`}
            style={{ animationDelay: `${i * 0.1}s`, animationFillMode: 'both' }}
          >
            <div className="flex items-start justify-between mb-2">
              <span className="text-xl">{card.icon}</span>
            </div>
            <div className={`text-2xl font-bold ${card.color} mb-0.5`}>
              {card.value}
            </div>
            {card.showStars && stats.averageRating > 0 && (
              <div className="mb-1">
                <StarRating rating={stats.averageRating} size="sm" />
              </div>
            )}
            <div className="text-xs text-slate-400">{card.label}</div>
            {card.sub && (
              <div className="text-xs text-slate-500 mt-1">{card.sub}</div>
            )}
          </div>
        ))}
      </div>

      {/* Secondary stats row */}
      <GlassCard hover={false} className="p-4">
        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
          {secondaryStats.map((stat, i) => (
            <div key={i} className="flex items-center gap-3">
              <span className="text-lg">{stat.icon}</span>
              <div>
                <div className={`text-lg font-semibold ${stat.color}`}>{stat.value}</div>
                <div className="text-xs text-slate-500">{stat.label}</div>
              </div>
            </div>
          ))}
        </div>
      </GlassCard>
    </div>
  );
}
