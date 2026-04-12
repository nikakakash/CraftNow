'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter, useParams } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AdminUserDto } from '@/lib/types';

export default function AdminUserDetailPage() {
  const { t } = useLanguage();
  const router = useRouter();
  const params = useParams();
  const userId = params.id as string;
  const [user, setUser] = useState<AdminUserDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const fetchUser = useCallback(async () => {
    try {
      const res = await api.admin.getUser(userId);
      setUser(res);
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

  if (loading) {
    return (
      <div className="flex items-center justify-center py-20">
        <div className="animate-spin rounded-full h-12 w-12 border-t-2 border-amber-500" />
      </div>
    );
  }

  if (error || !user) {
    return (
      <div className="text-center py-20 text-red-400">
        {error || t('admin.noData')}
      </div>
    );
  }

  return (
    <div className="space-y-6 max-w-4xl">
      {/* Back button */}
      <button
        onClick={() => router.push('/admin/users')}
        className="text-sm text-slate-400 hover:text-white transition-colors flex items-center gap-1"
      >
        &#8592; {t('admin.users')}
      </button>

      <h1 className="text-2xl font-bold text-white">{t('admin.userDetail')}</h1>

      {/* Profile card */}
      <div className="glass rounded-xl p-6">
        <div className="flex flex-col sm:flex-row gap-6">
          {/* Avatar */}
          <div className="shrink-0">
            {user.profilePhotoUrl ? (
              <img
                src={user.profilePhotoUrl}
                alt=""
                className="w-24 h-24 rounded-full object-cover border-2 border-amber-500/30"
              />
            ) : (
              <div className="w-24 h-24 rounded-full bg-amber-500/20 flex items-center justify-center text-amber-400 text-3xl font-bold border-2 border-amber-500/30">
                {user.fullName.charAt(0)}
              </div>
            )}
          </div>

          {/* Info */}
          <div className="flex-1 space-y-3">
            <h2 className="text-xl font-bold text-white">{user.fullName}</h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
              <div>
                <span className="text-slate-400">{t('admin.email')}: </span>
                <span className="text-white">{user.email}</span>
              </div>
              <div>
                <span className="text-slate-400">{t('admin.phone')}: </span>
                <span className="text-white">{user.phoneNumber}</span>
              </div>
              <div>
                <span className="text-slate-400">{t('admin.city')}: </span>
                <span className="text-white">{user.city || '-'}</span>
              </div>
              <div>
                <span className="text-slate-400">{t('admin.role')}: </span>
                <span className="text-amber-400 font-medium">{user.role}</span>
              </div>
              <div>
                <span className="text-slate-400">{t('admin.joined')}: </span>
                <span className="text-white">{new Date(user.createdAt).toLocaleDateString()}</span>
              </div>
            </div>
            {user.bio && (
              <div>
                <span className="text-slate-400 text-sm">{t('admin.bio')}: </span>
                <p className="text-slate-300 text-sm mt-1">{user.bio}</p>
              </div>
            )}

            {/* Status badges */}
            <div className="flex flex-wrap gap-2 pt-2">
              {user.isBanned ? (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-red-500/20 text-red-400 border border-red-500/30">
                  {t('admin.banned')}
                </span>
              ) : (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-green-500/20 text-green-400 border border-green-500/30">
                  {t('admin.active')}
                </span>
              )}
              {user.isVerified ? (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-green-500/20 text-green-400 border border-green-500/30">
                  &#10003; {t('admin.verified')}
                </span>
              ) : (
                <span className="px-3 py-1 rounded-full text-xs font-medium bg-slate-500/20 text-slate-400 border border-slate-500/30">
                  {t('admin.notVerified')}
                </span>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-3 gap-4">
        <div className="glass rounded-xl p-5 text-center">
          <div className="text-2xl font-bold text-white">{user.bookingsCount}</div>
          <div className="text-sm text-slate-400 mt-1">{t('admin.bookingsCount')}</div>
        </div>
        <div className="glass rounded-xl p-5 text-center">
          <div className="text-2xl font-bold text-white">{user.jobsCount}</div>
          <div className="text-sm text-slate-400 mt-1">{t('admin.jobsCount')}</div>
        </div>
        <div className="glass rounded-xl p-5 text-center">
          <div className="text-2xl font-bold text-white">{user.reviewsCount}</div>
          <div className="text-sm text-slate-400 mt-1">{t('admin.reviewsCount')}</div>
        </div>
      </div>

      {/* Actions */}
      <div className="glass rounded-xl p-6">
        <h3 className="text-lg font-semibold text-white mb-4">{t('admin.actions')}</h3>
        <div className="flex flex-wrap gap-3">
          {/* Change role */}
          <div className="flex items-center gap-2">
            <span className="text-sm text-slate-400">{t('admin.changeRole')}:</span>
            <select
              value=""
              onChange={(e) => {
                if (e.target.value) handleChangeRole(Number(e.target.value));
              }}
              className="bg-white/5 border border-white/10 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500/50"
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
                ? 'bg-green-500/20 text-green-400 hover:bg-green-500/30 border border-green-500/30'
                : 'bg-red-500/20 text-red-400 hover:bg-red-500/30 border border-red-500/30'
            }`}
          >
            {user.isBanned ? t('admin.unban') : t('admin.ban')}
          </button>

          {/* Verify */}
          <button
            onClick={handleVerify}
            className="px-4 py-2 rounded-lg text-sm font-medium bg-green-500/20 text-green-400 hover:bg-green-500/30 border border-green-500/30 transition-colors"
          >
            {t('admin.verify')}
          </button>

          {/* Make Admin */}
          <button
            onClick={handleMakeAdmin}
            className="px-4 py-2 rounded-lg text-sm font-medium bg-amber-500/20 text-amber-400 hover:bg-amber-500/30 border border-amber-500/30 transition-colors"
          >
            {t('admin.makeAdmin')}
          </button>

          {/* Delete */}
          <button
            onClick={handleDelete}
            className="px-4 py-2 rounded-lg text-sm font-medium bg-red-500/20 text-red-400 hover:bg-red-500/30 border border-red-500/30 transition-colors"
          >
            {t('admin.delete')}
          </button>
        </div>
      </div>
    </div>
  );
}
