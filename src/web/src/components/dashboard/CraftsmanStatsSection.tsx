'use client';

import { useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { BidStatus, BookingStatus, JobRequestStatus } from '@/lib/types';
import { StatsOverview, type CraftsmanStatsData } from './StatsOverview';

/**
 * Derives dashboard statistics client-side from the craftsman's own bookings /
 * jobs / profile. No dedicated stats endpoint exists yet — if the dataset grows,
 * this is the first candidate to move server-side as a <c>GET /api/v1/craftsmen/me/stats</c>.
 */
export function CraftsmanStatsSection() {
  const { user } = useAuth();
  const [stats, setStats] = useState<CraftsmanStatsData | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    async function fetchStats() {
      try {
        const [bookingsData, jobsData, profile] = await Promise.all([
          api.bookings.my({ pageSize: 100 }),
          api.jobs.my({ pageSize: 100 }),
          user?.userId ? api.craftsmen.get(user.userId) : Promise.resolve(null),
        ]);
        const bookings = bookingsData.items;
        const jobs = jobsData.items;

        const totalOrders = bookings.length;
        const completedOrders = bookings.filter(b => b.status === BookingStatus.Completed).length;
        const activeOrders = bookings.filter(b => b.status === BookingStatus.Accepted).length;
        const pendingOrders = bookings.filter(b => b.status === BookingStatus.Pending).length;
        const rejectedOrders = bookings.filter(b => b.status === BookingStatus.Rejected).length;

        const myBids = jobs.flatMap(j => j.bids.filter(b => b.craftsmanId === user?.userId));
        const totalBidsPlaced = myBids.length;
        const acceptedBids = myBids.filter(b => b.status === BidStatus.Accepted).length;
        const pendingBids = myBids.filter(b => b.status === BidStatus.Pending).length;
        const rejectedBids = myBids.filter(b => b.status === BidStatus.Rejected).length;

        const totalEarnings = myBids
          .filter(b => b.status === BidStatus.Accepted)
          .reduce((sum, b) => sum + b.price, 0);

        const completedJobs = jobs.filter(j =>
          j.status === JobRequestStatus.Completed &&
          j.bids.some(b => b.craftsmanId === user?.userId && b.status === BidStatus.Accepted)
        ).length;

        const activeJobBids = jobs.filter(j =>
          j.status === JobRequestStatus.InProgress &&
          j.bids.some(b => b.craftsmanId === user?.userId && b.status === BidStatus.Accepted)
        ).length;

        const acceptanceRate = totalBidsPlaced > 0
          ? Math.round((acceptedBids / totalBidsPlaced) * 100)
          : 0;

        setStats({
          totalOrders,
          completedOrders: completedOrders + completedJobs,
          activeOrders: activeOrders + activeJobBids,
          pendingOrders,
          rejectedOrders,
          totalBidsPlaced,
          acceptedBids,
          pendingBids,
          rejectedBids,
          totalEarnings,
          averageRating: profile?.averageRating ?? 0,
          acceptanceRate,
        });
      } catch (e) { if (process.env.NODE_ENV === 'development') console.error(e); }
      finally { setLoading(false); }
    }

    fetchStats();
  }, [user?.userId]);

  if (loading) return <StatsOverview stats={{} as CraftsmanStatsData} loading />;
  if (!stats) return null;
  return <StatsOverview stats={stats} />;
}
