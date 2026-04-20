'use client';

import { useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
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

export default function DashboardPage() {
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const { t } = useLanguage();
  const [activeTab, setActiveTab] = useState('');

  useEffect(() => {
    if (!authLoading && !user) router.push('/auth/login?redirect=/dashboard');
  }, [user, authLoading, router]);

  useEffect(() => {
    if (user && !activeTab) {
      setActiveTab(user.role === UserRole.Customer ? 'bookings' : 'orders');
    }
  }, [user, activeTab]);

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
            {activeTab === 'bookings' && <CustomerBookingsTab />}
            {activeTab === 'jobs' && <CustomerJobsTab />}
          </>
        ) : (
          <>
            {activeTab === 'orders' && <CraftsmanOrdersTab />}
            {activeTab === 'bids' && <CraftsmanBidsTab />}
          </>
        )}
      </div>
    </div>
  );
}
