'use client';

import { useState, useEffect } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AdminStatsDto } from '@/lib/types';

export default function AdminDashboard() {
  const { t } = useLanguage();
  const [stats, setStats] = useState<AdminStatsDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    api.admin
      .stats()
      .then(setStats)
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return (
      <div className="flex items-center justify-center py-20">
        <div className="animate-spin rounded-full h-12 w-12 border-t-2 border-amber-500" />
      </div>
    );
  }

  if (error || !stats) {
    return (
      <div className="text-center py-20 text-red-600 dark:text-red-400">
        {error || t('admin.noData')}
      </div>
    );
  }

  const statCards = [
    { label: t('admin.totalUsers'), value: stats.totalUsers, icon: '\uD83D\uDC65' },
    { label: t('admin.craftsmen'), value: stats.totalCraftsmen, icon: '\uD83D\uDD27' },
    { label: t('admin.customers'), value: stats.totalCustomers, icon: '\uD83C\uDFE0' },
    { label: t('admin.totalBookings'), value: stats.totalBookings, icon: '\uD83D\uDCCB' },
    { label: t('admin.totalJobs'), value: stats.totalJobs, icon: '\uD83D\uDCBC' },
    { label: t('admin.totalReviews'), value: stats.totalReviews, icon: '\u2B50' },
    { label: t('admin.totalBids'), value: stats.totalBids, icon: '\uD83D\uDCDD' },
    { label: t('admin.pendingBookings'), value: stats.pendingBookings, icon: '\u23F3' },
    { label: t('admin.openJobs'), value: stats.openJobs, icon: '\uD83D\uDCC2' },
  ];

  const maxBookingCount = Math.max(...Object.values(stats.bookingsByStatus), 1);
  const maxTradeCount = Math.max(...Object.values(stats.jobsByTrade), 1);

  return (
    <div className="space-y-8">
      <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.dashboard')}</h1>

      {/* Stats cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4">
        {statCards.map((card) => (
          <div
            key={card.label}
            className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-5 flex flex-col items-center text-center gap-2"
          >
            <span className="text-2xl">{card.icon}</span>
            <span className="text-3xl font-bold text-stone-900 dark:text-stone-100">{card.value}</span>
            <span className="text-sm text-stone-500 dark:text-stone-400">{card.label}</span>
          </div>
        ))}
      </div>

      {/* Bookings by status */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
        <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.bookingsByStatus')}</h2>
        <div className="space-y-3">
          {Object.entries(stats.bookingsByStatus).map(([status, count]) => (
            <div key={status} className="flex items-center gap-3">
              <span className="text-sm text-stone-700 dark:text-stone-300 w-28 shrink-0">{status}</span>
              <div className="flex-1 bg-stone-100 dark:bg-stone-800 rounded-full h-6 overflow-hidden">
                <div
                  className="h-full bg-gradient-to-r from-amber-500 to-amber-600 rounded-full transition-all duration-500 flex items-center justify-end pr-2"
                  style={{ width: `${Math.max((count / maxBookingCount) * 100, 5)}%` }}
                >
                  <span className="text-xs font-medium text-white">{count}</span>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>

      {/* Jobs by trade */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
        <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.jobsByTrade')}</h2>
        <div className="space-y-3">
          {Object.entries(stats.jobsByTrade).map(([trade, count]) => (
            <div key={trade} className="flex items-center gap-3">
              <span className="text-sm text-stone-700 dark:text-stone-300 w-28 shrink-0">{trade}</span>
              <div className="flex-1 bg-stone-100 dark:bg-stone-800 rounded-full h-6 overflow-hidden">
                <div
                  className="h-full bg-gradient-to-r from-blue-500 to-blue-600 rounded-full transition-all duration-500 flex items-center justify-end pr-2"
                  style={{ width: `${Math.max((count / maxTradeCount) * 100, 5)}%` }}
                >
                  <span className="text-xs font-medium text-white">{count}</span>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>

      {/* Recent users */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
        <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.recentUsers')}</h2>
        <div className="overflow-x-auto table-scroll-hint">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400">
                <th className="text-left py-3 px-3 bg-stone-50 dark:bg-stone-800">{t('admin.name')}</th>
                <th className="text-left py-3 px-3 bg-stone-50 dark:bg-stone-800">{t('admin.email')}</th>
                <th className="text-left py-3 px-3 bg-stone-50 dark:bg-stone-800">{t('admin.role')}</th>
                <th className="text-left py-3 px-3 bg-stone-50 dark:bg-stone-800">{t('admin.joined')}</th>
              </tr>
            </thead>
            <tbody>
              {stats.recentUsers.map((user) => (
                <tr key={user.id} className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 transition-colors">
                  <td className="py-3 px-3 text-stone-900 dark:text-stone-100">{user.fullName}</td>
                  <td className="py-3 px-3 text-stone-700 dark:text-stone-300">{user.email}</td>
                  <td className="py-3 px-3">
                    <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-amber-50 dark:bg-amber-500/10 text-amber-600 dark:text-amber-400">
                      {user.role}
                    </span>
                  </td>
                  <td className="py-3 px-3 text-stone-500 dark:text-stone-400">
                    {new Date(user.createdAt).toLocaleDateString()}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
