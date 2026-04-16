'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import {
  UserRole,
  BookingStatus,
  BidStatus,
  JobRequestStatus,
  JobRequestDto,
  BookingDto,
} from '@/lib/types';
import { DashboardTabs } from '@/components/dashboard/DashboardTabs';
import { BookingRow } from '@/components/dashboard/BookingRow';
import { JobRequestRow } from '@/components/dashboard/JobRequestRow';
import { StatsOverview, type CraftsmanStatsData } from '@/components/dashboard/StatsOverview';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';

// ---------- Customer tabs ----------

function CustomerBookings() {
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);
  const { t } = useLanguage();

  useEffect(() => {
    api.bookings
      .my()
      .then(setBookings)
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return (
      <div className="flex justify-center py-16">
        <Spinner size="lg" />
      </div>
    );
  }

  if (bookings.length === 0) {
    return (
      <EmptyState
        message={t('dashboard.noBookings')}
        icon={'\uD83D\uDCC5'}
      />
    );
  }

  return (
    <div className="flex flex-col gap-3">
      {bookings.map((booking) => (
        <BookingRow key={booking.id} booking={booking} isCustomer={true} />
      ))}
    </div>
  );
}

function CustomerJobs() {
  const { user } = useAuth();
  const { t } = useLanguage();
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchJobs = useCallback(async () => {
    try {
      const data = await api.jobs.my();
      setJobs(data.filter((j) => j.customerId === user?.userId));
    } catch {
      // silently handle
    } finally {
      setLoading(false);
    }
  }, [user?.userId]);

  useEffect(() => {
    fetchJobs();
  }, [fetchJobs]);

  const handleAcceptBid = async (jobId: string, bidId: string) => {
    try {
      await api.jobs.acceptBid(jobId, bidId);
      await fetchJobs();
    } catch {
      // silently handle
    }
  };

  const handleComplete = async (jobId: string) => {
    try {
      await api.jobs.complete(jobId);
      await fetchJobs();
    } catch {
      // silently handle
    }
  };

  const handleDelete = async (jobId: string) => {
    try {
      await api.jobs.delete(jobId);
      await fetchJobs();
    } catch {
      // silently handle
    }
  };

  if (loading) {
    return (
      <div className="flex justify-center py-16">
        <Spinner size="lg" />
      </div>
    );
  }

  if (jobs.length === 0) {
    return (
      <EmptyState
        message={t('dashboard.noJobs')}
        icon={'\uD83D\uDCCB'}
      />
    );
  }

  return (
    <div className="flex flex-col gap-3">
      {jobs.map((job) => (
        <JobRequestRow
          key={job.id}
          job={job}
          isOwner={true}
          onAcceptBid={handleAcceptBid}
          onComplete={handleComplete}
          onDelete={handleDelete}
        />
      ))}
    </div>
  );
}

// ---------- Craftsman tabs ----------

function CraftsmanOrders() {
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);
  const { t } = useLanguage();

  const fetchBookings = useCallback(async () => {
    try {
      const data = await api.bookings.my();
      setBookings(data);
    } catch {
      // silently handle
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchBookings();
  }, [fetchBookings]);

  const handleStatusUpdate = async (id: string, status: BookingStatus) => {
    try {
      await api.bookings.updateStatus(id, { status });
      await fetchBookings();
    } catch {
      // silently handle
    }
  };

  if (loading) {
    return (
      <div className="flex justify-center py-16">
        <Spinner size="lg" />
      </div>
    );
  }

  if (bookings.length === 0) {
    return (
      <EmptyState
        message={t('dashboard.noOrders')}
        icon={'\uD83D\uDCE6'}
      />
    );
  }

  return (
    <div className="flex flex-col gap-3">
      {bookings.map((booking) => (
        <BookingRow
          key={booking.id}
          booking={booking}
          isCustomer={false}
          onStatusUpdate={handleStatusUpdate}
        />
      ))}
    </div>
  );
}

function CraftsmanBids() {
  const { user } = useAuth();
  const { t } = useLanguage();
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.jobs
      .my()
      .then((data) =>
        setJobs(
          data.filter((j) =>
            j.bids.some((b) => b.craftsmanId === user?.userId)
          )
        )
      )
      .catch(() => {})
      .finally(() => setLoading(false));
  }, [user?.userId]);

  if (loading) {
    return (
      <div className="flex justify-center py-16">
        <Spinner size="lg" />
      </div>
    );
  }

  if (jobs.length === 0) {
    return (
      <EmptyState
        message={t('dashboard.noBids')}
        icon={'\uD83D\uDCDD'}
      />
    );
  }

  return (
    <div className="flex flex-col gap-3">
      {jobs.map((job) => (
        <JobRequestRow key={job.id} job={job} isOwner={false} />
      ))}
    </div>
  );
}

// ---------- Craftsman Stats ----------

function CraftsmanStatsSection() {
  const { user } = useAuth();
  const [stats, setStats] = useState<CraftsmanStatsData | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    async function fetchStats() {
      try {
        const [bookings, jobs, profile] = await Promise.all([
          api.bookings.my(),
          api.jobs.my(),
          user?.userId ? api.craftsmen.get(user.userId) : Promise.resolve(null),
        ]);

        // Booking stats
        const totalOrders = bookings.length;
        const completedOrders = bookings.filter(b => b.status === BookingStatus.Completed).length;
        const activeOrders = bookings.filter(b => b.status === BookingStatus.Accepted).length;
        const pendingOrders = bookings.filter(b => b.status === BookingStatus.Pending).length;
        const rejectedOrders = bookings.filter(b => b.status === BookingStatus.Rejected).length;

        // Bid stats — find all bids placed by this craftsman across all jobs
        const myBids = jobs.flatMap(j => j.bids.filter(b => b.craftsmanId === user?.userId));
        const totalBidsPlaced = myBids.length;
        const acceptedBids = myBids.filter(b => b.status === BidStatus.Accepted).length;
        const pendingBids = myBids.filter(b => b.status === BidStatus.Pending).length;
        const rejectedBids = myBids.filter(b => b.status === BidStatus.Rejected).length;

        // Earnings — sum of accepted bid prices
        const totalEarnings = myBids
          .filter(b => b.status === BidStatus.Accepted)
          .reduce((sum, b) => sum + b.price, 0);

        // Completed jobs (where craftsman's bid was accepted and job is completed)
        const completedJobs = jobs.filter(j =>
          j.status === JobRequestStatus.Completed &&
          j.bids.some(b => b.craftsmanId === user?.userId && b.status === BidStatus.Accepted)
        ).length;

        // Rating — get from any bid (same across all since it's profile rating)
        const averageRating = profile?.averageRating ?? 0;

        // Acceptance rate
        const acceptanceRate = totalBidsPlaced > 0
          ? Math.round((acceptedBids / totalBidsPlaced) * 100)
          : 0;

        setStats({
          totalOrders,
          completedOrders: completedOrders + completedJobs,
          activeOrders: activeOrders + jobs.filter(j =>
            j.status === JobRequestStatus.InProgress &&
            j.bids.some(b => b.craftsmanId === user?.userId && b.status === BidStatus.Accepted)
          ).length,
          pendingOrders,
          rejectedOrders,
          totalBidsPlaced,
          acceptedBids,
          pendingBids,
          rejectedBids,
          totalEarnings,
          averageRating,
          acceptanceRate,
        });
      } catch {
        // silently handle
      } finally {
        setLoading(false);
      }
    }

    fetchStats();
  }, [user?.userId]);

  if (loading) return <StatsOverview stats={{} as CraftsmanStatsData} loading />;
  if (!stats) return null;

  return <StatsOverview stats={stats} />;
}

// ---------- Main dashboard ----------

export default function DashboardPage() {
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const { t } = useLanguage();
  const [activeTab, setActiveTab] = useState('');

  const CUSTOMER_TABS = [
    { key: 'bookings', label: t('dashboard.customerBookings') },
    { key: 'jobs', label: t('dashboard.customerJobs') },
  ];

  const CRAFTSMAN_TABS = [
    { key: 'orders', label: t('dashboard.craftsmanOrders') },
    { key: 'bids', label: t('dashboard.craftsmanBids') },
  ];

  useEffect(() => {
    if (!authLoading && !user) {
      router.push('/auth/login?redirect=/dashboard');
    }
  }, [user, authLoading, router]);

  useEffect(() => {
    if (user && !activeTab) {
      setActiveTab(
        user.role === UserRole.Customer ? 'bookings' : 'orders'
      );
    }
  }, [user, activeTab]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (!user) {
    return null;
  }

  const isCustomer = user.role === UserRole.Customer;
  const tabs = isCustomer ? CUSTOMER_TABS : CRAFTSMAN_TABS;

  return (
    <div className="min-h-screen py-8 px-4">
      <div className="max-w-6xl mx-auto">
        {/* Header */}
        <div className="mb-8">
          <h1 className="text-3xl font-bold text-stone-900 dark:text-stone-100">
            {t('dashboard.title')}
          </h1>
          <p className="text-stone-500 dark:text-stone-400 mt-1">
            {t('dashboard.greeting')}{user.fullName}!
          </p>
        </div>

        {/* Stats for craftsmen */}
        {!isCustomer && <CraftsmanStatsSection />}

        {/* Tabs */}
        <div className="mb-6">
          <DashboardTabs
            tabs={tabs}
            activeTab={activeTab}
            onTabChange={setActiveTab}
          />
        </div>

        {/* Tab content */}
        {isCustomer ? (
          <>
            {activeTab === 'bookings' && <CustomerBookings />}
            {activeTab === 'jobs' && <CustomerJobs />}
          </>
        ) : (
          <>
            {activeTab === 'orders' && <CraftsmanOrders />}
            {activeTab === 'bids' && <CraftsmanBids />}
          </>
        )}
      </div>
    </div>
  );
}
