'use client';

import { useState } from 'react';
import { useLanguage } from '@/lib/i18n';
import { formatGEL } from '@/lib/utils';
import { Kicker } from '@/components/editorial/Kicker';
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

// ---------------------------------------------------------------------------
// Single editorial stat tile — serif value, kicker label, hover accent border
// ---------------------------------------------------------------------------
function StatTile({
  label,
  value,
  sub,
  subColor,
  icon: Icon,
  accent,
}: {
  label: string;
  value: string;
  sub?: string;
  subColor?: string;
  icon: React.ComponentType<{ className?: string }>;
  accent?: boolean;
}) {
  const [hover, setHover] = useState(false);

  return (
    <div
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      style={{
        padding: '28px 28px 26px',
        borderRadius: 16,
        border: `1px solid ${hover ? 'var(--accent)' : 'var(--line-soft)'}`,
        background: 'var(--paper-warm)',
        position: 'relative',
        overflow: 'hidden',
        transition: 'border-color 0.25s',
      }}
    >
      <div
        className="flex justify-between items-start"
        style={{ marginBottom: 18 }}
      >
        <Kicker>{label}</Kicker>
        <div
          className="inline-flex items-center justify-center"
          style={{
            width: 32,
            height: 32,
            borderRadius: 10,
            background: accent ? 'var(--accent-soft)' : 'var(--paper)',
            color: accent ? 'var(--accent)' : 'var(--muted)',
          }}
        >
          <Icon className="w-4 h-4" />
        </div>
      </div>
      <div
        className="serif"
        style={{
          fontSize: 'clamp(28px, 3vw, 44px)',
          lineHeight: 0.9,
          letterSpacing: '-0.035em',
          fontWeight: 400,
          whiteSpace: 'nowrap',
          color: 'var(--ink)',
        }}
      >
        {value}
      </div>
      {sub && (
        <div
          className="font-mono"
          style={{
            marginTop: 10,
            fontSize: 12,
            color: subColor || 'var(--accent)',
            letterSpacing: '0.04em',
          }}
        >
          {sub}
        </div>
      )}
    </div>
  );
}

// ---------------------------------------------------------------------------
// Stats grid — 4 tiles responsive
// ---------------------------------------------------------------------------
export function StatsOverview({ stats, loading }: StatsOverviewProps) {
  const { t } = useLanguage();

  if (loading) {
    return (
      <div className="grid grid-cols-2 md:grid-cols-4 gap-3.5">
        {[1, 2, 3, 4].map((i) => (
          <div
            key={i}
            className="animate-pulse"
            style={{
              height: 160,
              borderRadius: 16,
              border: '1px solid var(--line-soft)',
              background: 'var(--paper-warm)',
            }}
          />
        ))}
      </div>
    );
  }

  const completionPct =
    stats.totalOrders > 0
      ? Math.round((stats.completedOrders / stats.totalOrders) * 100)
      : 0;

  const cards = [
    {
      icon: ClipboardList,
      value: stats.totalOrders.toString(),
      label: t('stats.totalOrders'),
      sub: `+${stats.activeOrders} ${t('stats.active')}`,
      subColor: '#2FB673',
      accent: false,
    },
    {
      icon: CheckCircle,
      value: stats.completedOrders.toString(),
      label: t('stats.completedJobs'),
      sub: `${completionPct}% ${t('stats.completed')}`,
      subColor: 'var(--muted)',
      accent: false,
    },
    {
      icon: DollarSign,
      value: formatGEL(stats.totalEarnings),
      label: t('stats.earnings'),
      sub: `${stats.acceptedBids} ${t('stats.deals')}`,
      subColor: 'var(--accent)',
      accent: true,
    },
    {
      icon: Star,
      value: stats.averageRating > 0 ? stats.averageRating.toFixed(1) : '—',
      label: t('stats.rating'),
      sub: stats.averageRating > 0 ? '★'.repeat(Math.round(stats.averageRating)) : undefined,
      subColor: 'var(--accent)',
      accent: true,
    },
  ];

  return (
    <div className="grid grid-cols-2 md:grid-cols-4 gap-3.5">
      {cards.map((card, i) => (
        <StatTile key={i} {...card} />
      ))}
    </div>
  );
}
