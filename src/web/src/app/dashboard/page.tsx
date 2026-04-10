'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { api } from '@/lib/api';
import {
  UserRole,
  BookingStatus,
  JobRequestDto,
  BookingDto,
} from '@/lib/types';
import { DashboardTabs } from '@/components/dashboard/DashboardTabs';
import { BookingRow } from '@/components/dashboard/BookingRow';
import { JobRequestRow } from '@/components/dashboard/JobRequestRow';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';

// ---------- Customer tabs ----------

function CustomerBookings() {
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);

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
        message={'\u10EF\u10D4\u10E0 \u10EF\u10D0\u10D5\u10E8\u10D0\u10DC\u10D8 \u10D0\u10E0 \u10D2\u10D0\u10E5\u10D5\u10D7'}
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
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchJobs = useCallback(async () => {
    try {
      const data = await api.jobs.list();
      setJobs(data.items.filter((j) => j.customerId === user?.userId));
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
        message={'\u10EF\u10D4\u10E0 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD \u10D0\u10E0 \u10D2\u10D0\u10DC\u10D2\u10D8\u10D7\u10D0\u10D5\u10E1\u10D4\u10D1\u10D8\u10D0\u10D7'}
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
        />
      ))}
    </div>
  );
}

// ---------- Craftsman tabs ----------

function CraftsmanOrders() {
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);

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
        message={'\u10EF\u10D4\u10E0 \u10E8\u10D4\u10D9\u10D5\u10D4\u10D7\u10D0 \u10D0\u10E0 \u10D2\u10D0\u10E5\u10D5\u10D7'}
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
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.jobs
      .list()
      .then((data) =>
        setJobs(
          data.items.filter((j) =>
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
        message={'\u10EF\u10D4\u10E0 \u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D0 \u10D0\u10E0 \u10D2\u10D0\u10D2\u10D8\u10D9\u10D4\u10D7\u10D4\u10D1\u10D8\u10D0\u10D7'}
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

// ---------- Main dashboard ----------

const CUSTOMER_TABS = [
  { key: 'bookings', label: '\u10E9\u10D4\u10DB\u10D8 \u10EF\u10D0\u10D5\u10E8\u10DC\u10D4\u10D1\u10D8' },
  { key: 'jobs', label: '\u10E9\u10D4\u10DB\u10D8 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8' },
];

const CRAFTSMAN_TABS = [
  { key: 'orders', label: '\u10E8\u10D4\u10D9\u10D5\u10D4\u10D7\u10D4\u10D1\u10D8' },
  { key: 'bids', label: '\u10E9\u10D4\u10DB\u10D8 \u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D4\u10D1\u10D8' },
];

export default function DashboardPage() {
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const [activeTab, setActiveTab] = useState('');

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
      <div className="min-h-screen page-glow flex items-center justify-center">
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
    <div className="min-h-screen page-glow py-8 px-4">
      <div className="max-w-6xl mx-auto">
        {/* Header */}
        <div className="mb-8">
          <h1 className="text-3xl font-bold text-white">
            {'\u10E9\u10D4\u10DB\u10D8 \u10DE\u10D0\u10DC\u10D4\u10DA\u10D8'}
          </h1>
          <p className="text-slate-400 mt-1">
            {'\u10D2\u10D0\u10DB\u10D0\u10E0\u10EF\u10DD\u10D1\u10D0, '}{user.fullName}!
          </p>
        </div>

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
