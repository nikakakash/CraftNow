'use client';

import { Suspense, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { UserRole } from '@/lib/types';
import { DashboardTabs } from '@/components/dashboard/DashboardTabs';
import { CustomerBookingsTab } from '@/components/dashboard/CustomerBookingsTab';
import { CustomerJobsTab } from '@/components/dashboard/CustomerJobsTab';
import { CraftsmanOrdersTab } from '@/components/dashboard/CraftsmanOrdersTab';
import { CraftsmanBidsTab } from '@/components/dashboard/CraftsmanBidsTab';
import { CraftsmanStatsSection } from '@/components/dashboard/CraftsmanStatsSection';
import { Spinner } from '@/components/ui/Spinner';

// Valid tab keys per role. Used to validate a ?tab= query param before trusting
// it — a bad or mismatched value falls back to the role's default tab.
const CUSTOMER_TABS = ['bookings', 'jobs'] as const;
const CRAFTSMAN_TABS = ['orders', 'bids'] as const;

function DashboardContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { user, isLoading: authLoading } = useAuth();
  const { t } = useLanguage();
  const [activeTab, setActiveTab] = useState('');
  // Propagated to tab components so they can scroll + visually highlight the
  // specific row that matches — used by the bid notifications (see
  // `JobRequestService.PlaceBidAsync` for the link shape).
  const highlightId = searchParams.get('highlight') ?? null;

  useEffect(() => {
    if (!authLoading && !user) router.push('/auth/login?redirect=/dashboard');
  }, [user, authLoading, router]);

  useEffect(() => {
    if (!user || activeTab) return;

    // Trust `?tab=` if it matches a valid tab for this user's role.
    // Otherwise fall back to the role's default landing tab.
    const requested = searchParams.get('tab');
    const validTabs =
      user.role === UserRole.Customer ? CUSTOMER_TABS : CRAFTSMAN_TABS;
    const matched = validTabs.find((k) => k === requested);
    setActiveTab(
      matched ??
        (user.role === UserRole.Customer ? 'bookings' : 'orders'),
    );
  }, [user, activeTab, searchParams]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }
  if (!user) return null;

  const isCustomer = user.role === UserRole.Customer;
  const tabs = isCustomer
    ? [
        { key: 'bookings', label: t('dashboard.customerBookings') },
        { key: 'jobs', label: t('dashboard.customerJobs') },
      ]
    : [
        { key: 'orders', label: t('dashboard.craftsmanOrders') },
        { key: 'bids', label: t('dashboard.craftsmanBids') },
      ];

  return (
    <div className="min-h-screen py-8 px-4">
      <div className="max-w-6xl mx-auto">
        <div className="mb-8">
          <h1 className="text-3xl font-bold text-stone-900 dark:text-stone-100">
            {t('dashboard.title')}
          </h1>
          <p className="text-stone-500 dark:text-stone-400 mt-1">
            {t('dashboard.greeting')}{user.fullName}!
          </p>
        </div>

        {!isCustomer && <CraftsmanStatsSection />}

        <div className="mb-6">
          <DashboardTabs tabs={tabs} activeTab={activeTab} onTabChange={setActiveTab} />
        </div>

        {isCustomer ? (
          <>
            {activeTab === 'bookings' && <CustomerBookingsTab highlightId={highlightId} />}
            {activeTab === 'jobs' && <CustomerJobsTab highlightId={highlightId} />}
          </>
        ) : (
          <>
            {activeTab === 'orders' && <CraftsmanOrdersTab highlightId={highlightId} />}
            {activeTab === 'bids' && <CraftsmanBidsTab highlightId={highlightId} />}
          </>
        )}
      </div>
    </div>
  );
}

/**
 * Dashboard's `?tab=` + `?highlight=` query params require `useSearchParams`,
 * which must live inside a `<Suspense>` boundary per Next.js App Router rules.
 */
export default function DashboardPage() {
  return (
    <Suspense fallback={<div className="min-h-screen" />}>
      <DashboardContent />
    </Suspense>
  );
}
