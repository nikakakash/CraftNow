'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter, useParams } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AdminUserDto, CustomerCrmDto } from '@/lib/types';
import { formatGEL, imageUrl } from '@/lib/utils';
import { useErrorMessage } from '@/lib/i18n';

export default function AdminUserDetailPage() {
  const { t } = useLanguage();
  const router = useRouter();
  const params = useParams();
  const userId = params.id as string;
  const [user, setUser] = useState<AdminUserDto | null>(null);
  const [crm, setCrm] = useState<CustomerCrmDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const errMsg = useErrorMessage();

  // Credit grant state (craftsman only)
  const [creditBalance, setCreditBalance] = useState<number | null>(null);
  const [grantAmount, setGrantAmount] = useState('');
  const [grantReason, setGrantReason] = useState('');
  const [granting, setGranting] = useState(false);
  const [deducting, setDeducting] = useState(false);
  const [grantSuccess, setGrantSuccess] = useState('');

  const fetchUser = useCallback(async () => {
    try {
      const res = await api.admin.getUser(userId);
      setUser(res);
      if (res.role === 'Customer') {
        try {
          const crmRes = await api.admin.customerCrm(userId);
          setCrm(crmRes);
        } catch {
          setCrm(null);
        }
      }
      if (res.role === 'Craftsman') {
        try {
          const { items } = await api.admin.creditBalances(1, 500);
          const found = items.find((b) => b.craftsmanId === userId);
          setCreditBalance(found?.balance ?? 0);
        } catch {
          setCreditBalance(0);
        }
      }
    } catch (e: any) {
      setError(e.message);
    } finally {
      setLoading(false);
    }
  }, [userId]);

  useEffect(() => {
    fetchUser();
  }, [fetchUser]);

  const handleBan = async () => {
    if (!user) return;
    const msg = user.isBanned ? t('admin.confirmUnban') : t('admin.confirmBan');
    if (!window.confirm(msg)) return;
    try {
      await api.admin.updateUser(user.id, { isBanned: !user.isBanned });
      fetchUser();
    } catch {
      // ignore
    }
  };

  const handleVerify = async () => {
    if (!user) return;
    if (user.isVerified) {
      if (!window.confirm(t('admin.confirmRevoke'))) return;
    }
    try {
      await api.admin.updateUser(user.id, { isVerified: !user.isVerified });
      fetchUser();
    } catch {
      // ignore
    }
  };

  const handleMakeAdmin = async () => {
    if (!user) return;
    if (!window.confirm(t('admin.confirmMakeAdmin'))) return;
    try {
      await api.admin.makeAdmin(user.id);
      fetchUser();
    } catch {
      // ignore
    }
  };

  const handleChangeRole = async (role: number) => {
    if (!user) return;
    try {
      await api.admin.updateUser(user.id, { role });
      fetchUser();
    } catch {
      // ignore
    }
  };

  const handleDelete = async () => {
    if (!user) return;
    if (!window.confirm(t('admin.confirmDelete'))) return;
    try {
      await api.admin.deleteUser(user.id);
      router.push('/admin/users');
    } catch {
      // ignore
    }
  };

  const handleGrantCredits = async () => {
    const amount = parseInt(grantAmount, 10);
    if (!amount || amount < 1 || amount > 1000) return;
    setGranting(true);
    setGrantSuccess('');
    try {
      const result = await api.admin.grantCredits({
        craftsmanId: userId,
        credits: amount,
        reason: grantReason || undefined,
      });
      setCreditBalance(result.balance);
      setGrantAmount('');
      setGrantReason('');
      setGrantSuccess(`Granted ${amount} credits. New balance: ${result.balance}`);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setGranting(false);
    }
  };

  const handleDeductCredits = async () => {
    const amount = parseInt(grantAmount, 10);
    if (!amount || amount < 1 || amount > 1000) return;
    if (!window.confirm(`Deduct ${amount} credits from this craftsman?`)) return;
    setDeducting(true);
    setGrantSuccess('');
    try {
      const result = await api.admin.deductCredits({
        craftsmanId: userId,
        credits: amount,
        reason: grantReason || undefined,
      });
      setCreditBalance(result.balance);
      setGrantAmount('');
      setGrantReason('');
      setGrantSuccess(`Deducted ${amount} credits. New balance: ${result.balance}`);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setDeducting(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center py-20">
        <div className="animate-spin rounded-full h-12 w-12 border-t-2 border-amber-500" />
      </div>
    );
  }

  if (error || !user) {
    return (
      <div className="text-center py-20 text-red-600 dark:text-red-400">
        {error || t('admin.noData')}
      </div>
    );
  }

  return (
    <div className="space-y-6 max-w-4xl">
      {/* Back button */}
      <button
        onClick={() => router.push('/admin/users')}
        className="text-sm text-stone-500 dark:text-stone-400 hover:text-stone-900 dark:hover:text-stone-100 transition-colors flex items-center gap-1"
      >
        &#8592; {t('admin.users')}
      </button>

      <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.userDetail')}</h1>

      {/* Profile card */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
        <div className="flex flex-col sm:flex-row gap-6">
          {/* Avatar */}
          <div className="shrink-0">
            {user.profilePhotoUrl ? (
              // D3: same H9 belt-and-braces as the users list page.
              <img
                src={imageUrl(user.profilePhotoUrl)}
                alt=""
                className="w-24 h-24 rounded-full object-cover border-2 border-amber-500/30"
              />
            ) : (
              <div className="w-24 h-24 rounded-full bg-amber-50 dark:bg-amber-500/10 flex items-center justify-center text-amber-600 dark:text-amber-400 text-3xl font-bold border-2 border-amber-500/30">
                {user.fullName.charAt(0)}
              </div>
            )}
          </div>

          {/* Info */}
          <div className="flex-1 space-y-3">
            <h2 className="text-xl font-bold text-stone-900 dark:text-stone-100">{user.fullName}</h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
              <div>
                <span className="text-stone-500 dark:text-stone-400">{t('admin.email')}: </span>
                <span className="text-stone-900 dark:text-stone-100">{user.email}</span>
              </div>
              <div>
                <span className="text-stone-500 dark:text-stone-400">{t('admin.phone')}: </span>
                <span className="text-stone-900 dark:text-stone-100">{user.phoneNumber}</span>
              </div>
              <div>
                <span className="text-stone-500 dark:text-stone-400">{t('admin.city')}: </span>
                <span className="text-stone-900 dark:text-stone-100">{user.city || '-'}</span>
              </div>
              <div>
                <span className="text-stone-500 dark:text-stone-400">{t('admin.role')}: </span>
                <span className="text-amber-600 dark:text-amber-400 font-medium">{user.role}</span>
              </div>
              <div>
                <span className="text-stone-500 dark:text-stone-400">{t('admin.joined')}: </span>
                <span className="text-stone-900 dark:text-stone-100">{new Date(user.createdAt).toLocaleDateString()}</span>
              </div>
            </div>
            {user.bio && (
              <div>
                <span className="text-stone-500 dark:text-stone-400 text-sm">{t('admin.bio')}: </span>
                <p className="text-stone-700 dark:text-stone-300 text-sm mt-1 ugc-text">{user.bio}</p>
              </div>
            )}

            {/* Status badges */}
            <div className="flex flex-wrap gap-2 pt-2">
              {user.isBanned ? (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 border border-red-200 dark:border-red-500/30">
                  {t('admin.banned')}
                </span>
              ) : (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400 border border-green-200 dark:border-green-500/30">
                  {t('admin.active')}
                </span>
              )}
              {user.isVerified ? (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400 border border-green-200 dark:border-green-500/30">
                  &#10003; {t('admin.verified')}
                </span>
              ) : (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-stone-100 dark:bg-stone-800 text-stone-500 dark:text-stone-400 border border-stone-200 dark:border-stone-700">
                  {t('admin.notVerified')}
                </span>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* CRM panel (customers only) */}
      {crm && user.role === 'Customer' && (
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
          <h3 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.crmTitle')}</h3>
          <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
            <div>
              <div className="text-xs uppercase tracking-wide text-stone-500 dark:text-stone-400 mb-1">
                {t('admin.lifetimeSpend')}
              </div>
              <div className="text-xl font-bold text-amber-600 dark:text-amber-400">
                {formatGEL(crm.lifetimeSpend)}
              </div>
            </div>
            <div>
              <div className="text-xs uppercase tracking-wide text-stone-500 dark:text-stone-400 mb-1">
                {t('admin.totalBookings')}
              </div>
              <div className="text-xl font-bold text-stone-900 dark:text-stone-100">
                {crm.completedBookings} / {crm.totalBookings}
              </div>
            </div>
            <div>
              <div className="text-xs uppercase tracking-wide text-stone-500 dark:text-stone-400 mb-1">
                {t('admin.reviewsLeft')}
              </div>
              <div className="text-xl font-bold text-stone-900 dark:text-stone-100">{crm.reviewsLeft}</div>
            </div>
            <div>
              <div className="text-xs uppercase tracking-wide text-stone-500 dark:text-stone-400 mb-1">
                {t('admin.lastBooking')}
              </div>
              <div className="text-sm font-medium text-stone-700 dark:text-stone-300">
                {crm.lastBookingAt ? new Date(crm.lastBookingAt).toLocaleDateString() : '—'}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Credits section (craftsman only) */}
      {user.role === 'Craftsman' && creditBalance !== null && (
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
          <h3 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('credits.balance')}</h3>
          <div className="flex items-center gap-6 mb-4">
            <div>
              <div className="text-xs uppercase tracking-wide text-stone-500 dark:text-stone-400 mb-1">
                {t('credits.balance')}
              </div>
              <div className="text-3xl font-bold text-amber-600 dark:text-amber-400">
                {creditBalance}
              </div>
            </div>
          </div>
          <div className="flex flex-wrap items-end gap-3">
            <div>
              <label className="block text-xs text-stone-500 dark:text-stone-400 mb-1">
                {t('credits.creditsSpent')}
              </label>
              <input
                type="number"
                min="1"
                max="1000"
                value={grantAmount}
                onChange={(e) => setGrantAmount(e.target.value)}
                placeholder="10"
                className="w-24 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-3 py-2 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
              />
            </div>
            <div className="flex-1">
              <label className="block text-xs text-stone-500 dark:text-stone-400 mb-1">
                Reason
              </label>
              <input
                type="text"
                value={grantReason}
                onChange={(e) => setGrantReason(e.target.value)}
                placeholder="Promotion, refund, etc."
                maxLength={500}
                className="w-full bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-3 py-2 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
              />
            </div>
            <button
              onClick={handleGrantCredits}
              disabled={granting || deducting || !grantAmount}
              className="px-4 py-2 rounded-lg text-sm font-medium bg-amber-50 dark:bg-amber-500/10 text-amber-600 dark:text-amber-400 hover:bg-amber-100 dark:hover:bg-amber-500/20 border border-amber-200 dark:border-amber-500/30 transition-colors disabled:opacity-50"
            >
              {granting ? '...' : 'Grant Credits'}
            </button>
            <button
              onClick={handleDeductCredits}
              disabled={granting || deducting || !grantAmount}
              className="px-4 py-2 rounded-lg text-sm font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 border border-red-200 dark:border-red-500/30 transition-colors disabled:opacity-50"
            >
              {deducting ? '...' : 'Deduct Credits'}
            </button>
          </div>
          {grantSuccess && (
            <p className="text-sm text-green-600 dark:text-green-400 mt-2">{grantSuccess}</p>
          )}
        </div>
      )}

      {/* Stats */}
      <div className="grid grid-cols-3 gap-4">
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-5 text-center">
          <div className="text-2xl font-bold text-stone-900 dark:text-stone-100">{user.bookingsCount}</div>
          <div className="text-sm text-stone-500 dark:text-stone-400 mt-1">{t('admin.bookingsCount')}</div>
        </div>
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-5 text-center">
          <div className="text-2xl font-bold text-stone-900 dark:text-stone-100">{user.jobsCount}</div>
          <div className="text-sm text-stone-500 dark:text-stone-400 mt-1">{t('admin.jobsCount')}</div>
        </div>
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-5 text-center">
          <div className="text-2xl font-bold text-stone-900 dark:text-stone-100">{user.reviewsCount}</div>
          <div className="text-sm text-stone-500 dark:text-stone-400 mt-1">{t('admin.reviewsCount')}</div>
        </div>
      </div>

      {/* Actions */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
        <h3 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">{t('admin.actions')}</h3>
        <div className="flex flex-wrap gap-3">
          {/* Change role */}
          <div className="flex items-center gap-2">
            <span className="text-sm text-stone-500 dark:text-stone-400">{t('admin.changeRole')}:</span>
            <select
              value=""
              onChange={(e) => {
                if (e.target.value) handleChangeRole(Number(e.target.value));
              }}
              className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-3 py-2 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
            >
              <option value="">--</option>
              <option value="1">{t('admin.customer')}</option>
              <option value="2">{t('admin.craftsman')}</option>
            </select>
          </div>

          {/* Ban / Unban */}
          <button
            onClick={handleBan}
            className={`px-4 py-2 rounded-lg text-sm font-medium transition-colors ${
              user.isBanned
                ? 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400 hover:bg-green-100 dark:hover:bg-green-500/20 border border-green-200 dark:border-green-500/30'
                : 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 border border-red-200 dark:border-red-500/30'
            }`}
          >
            {user.isBanned ? t('admin.unban') : t('admin.ban')}
          </button>

          {/* Verify / Revoke */}
          <button
            onClick={handleVerify}
            className={`px-4 py-2 rounded-lg text-sm font-medium transition-colors ${
              user.isVerified
                ? 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 border border-red-200 dark:border-red-500/30'
                : 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400 hover:bg-green-100 dark:hover:bg-green-500/20 border border-green-200 dark:border-green-500/30'
            }`}
          >
            {user.isVerified ? t('admin.revokeVerification') : t('admin.verify')}
          </button>

          {/* Make Admin */}
          <button
            onClick={handleMakeAdmin}
            className="px-4 py-2 rounded-lg text-sm font-medium bg-amber-50 dark:bg-amber-500/10 text-amber-600 dark:text-amber-400 hover:bg-amber-100 dark:hover:bg-amber-500/20 border border-amber-200 dark:border-amber-500/30 transition-colors"
          >
            {t('admin.makeAdmin')}
          </button>

          {/* Delete */}
          <button
            onClick={handleDelete}
            className="px-4 py-2 rounded-lg text-sm font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 border border-red-200 dark:border-red-500/30 transition-colors"
          >
            {t('admin.delete')}
          </button>
        </div>
      </div>
    </div>
  );
}
