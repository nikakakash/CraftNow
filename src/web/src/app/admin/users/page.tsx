'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AdminUserDto, PaginatedResponse } from '@/lib/types';

export default function AdminUsersPage() {
  const { t } = useLanguage();
  const router = useRouter();
  const [data, setData] = useState<PaginatedResponse<AdminUserDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const fetchUsers = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.admin.users({
        role: roleFilter || undefined,
        search: search || undefined,
        page,
        pageSize,
      });
      setData(res);
    } catch {
      // ignore
    } finally {
      setLoading(false);
    }
  }, [search, roleFilter, page]);

  useEffect(() => {
    fetchUsers();
  }, [fetchUsers]);

  const handleBan = async (user: AdminUserDto) => {
    const msg = user.isBanned ? t('admin.confirmUnban') : t('admin.confirmBan');
    if (!window.confirm(msg)) return;
    try {
      await api.admin.updateUser(user.id, { isBanned: !user.isBanned });
      fetchUsers();
    } catch {
      // ignore
    }
  };

  const handleVerify = async (user: AdminUserDto) => {
    try {
      await api.admin.updateUser(user.id, { isVerified: true });
      fetchUsers();
    } catch {
      // ignore
    }
  };

  const handleDelete = async (user: AdminUserDto) => {
    if (!window.confirm(t('admin.confirmDelete'))) return;
    try {
      await api.admin.deleteUser(user.id);
      fetchUsers();
    } catch {
      // ignore
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-white">{t('admin.users')}</h1>

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <input
          type="text"
          placeholder={t('admin.search')}
          value={search}
          onChange={(e) => {
            setSearch(e.target.value);
            setPage(1);
          }}
          className="flex-1 bg-white/5 border border-white/10 rounded-lg px-4 py-2.5 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-amber-500/50"
        />
        <select
          value={roleFilter}
          onChange={(e) => {
            setRoleFilter(e.target.value);
            setPage(1);
          }}
          className="bg-white/5 border border-white/10 rounded-lg px-4 py-2.5 text-sm text-white focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allRoles')}</option>
          <option value="Customer">{t('admin.customer')}</option>
          <option value="Craftsman">{t('admin.craftsman')}</option>
        </select>
      </div>

      {/* Table */}
      <div className="glass rounded-xl overflow-hidden">
        {loading ? (
          <div className="flex justify-center py-16">
            <div className="animate-spin rounded-full h-10 w-10 border-t-2 border-amber-500" />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="text-center py-16 text-slate-400">{t('admin.noData')}</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-white/10 text-slate-400">
                  <th className="text-left py-3 px-4">{t('admin.name')}</th>
                  <th className="text-left py-3 px-4 hidden md:table-cell">{t('admin.email')}</th>
                  <th className="text-left py-3 px-4 hidden lg:table-cell">{t('admin.phone')}</th>
                  <th className="text-left py-3 px-4">{t('admin.role')}</th>
                  <th className="text-left py-3 px-4">{t('admin.status')}</th>
                  <th className="text-left py-3 px-4 hidden sm:table-cell">{t('admin.verified')}</th>
                  <th className="text-left py-3 px-4 hidden lg:table-cell">{t('admin.joined')}</th>
                  <th className="text-right py-3 px-4">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((user) => (
                  <tr
                    key={user.id}
                    onClick={() => router.push(`/admin/users/${user.id}`)}
                    className="border-b border-white/5 hover:bg-white/5 cursor-pointer transition-colors"
                  >
                    <td className="py-3 px-4">
                      <div className="flex items-center gap-2">
                        {user.profilePhotoUrl ? (
                          <img
                            src={user.profilePhotoUrl}
                            alt=""
                            className="w-8 h-8 rounded-full object-cover"
                          />
                        ) : (
                          <div className="w-8 h-8 rounded-full bg-amber-500/20 flex items-center justify-center text-amber-400 text-xs font-bold">
                            {user.fullName.charAt(0)}
                          </div>
                        )}
                        <span className="text-white font-medium">{user.fullName}</span>
                      </div>
                    </td>
                    <td className="py-3 px-4 text-slate-300 hidden md:table-cell">{user.email}</td>
                    <td className="py-3 px-4 text-slate-300 hidden lg:table-cell">{user.phoneNumber}</td>
                    <td className="py-3 px-4">
                      <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-amber-500/20 text-amber-400">
                        {user.role}
                      </span>
                    </td>
                    <td className="py-3 px-4">
                      {user.isBanned ? (
                        <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-red-500/20 text-red-400">
                          {t('admin.banned')}
                        </span>
                      ) : (
                        <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-green-500/20 text-green-400">
                          {t('admin.active')}
                        </span>
                      )}
                    </td>
                    <td className="py-3 px-4 hidden sm:table-cell">
                      {user.isVerified ? (
                        <span className="text-green-400 text-lg" title={t('admin.verified')}>&#10003;</span>
                      ) : (
                        <span className="text-slate-500 text-lg">&#8212;</span>
                      )}
                    </td>
                    <td className="py-3 px-4 text-slate-400 hidden lg:table-cell">
                      {new Date(user.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right" onClick={(e) => e.stopPropagation()}>
                      <div className="flex items-center justify-end gap-1">
                        <button
                          onClick={() => handleBan(user)}
                          className={`px-2 py-1 rounded text-xs font-medium transition-colors ${
                            user.isBanned
                              ? 'bg-green-500/20 text-green-400 hover:bg-green-500/30'
                              : 'bg-red-500/20 text-red-400 hover:bg-red-500/30'
                          }`}
                        >
                          {user.isBanned ? t('admin.unban') : t('admin.ban')}
                        </button>
                        {!user.isVerified && (
                          <button
                            onClick={() => handleVerify(user)}
                            className="px-2 py-1 rounded text-xs font-medium bg-green-500/20 text-green-400 hover:bg-green-500/30 transition-colors"
                          >
                            {t('admin.verify')}
                          </button>
                        )}
                        <button
                          onClick={() => handleDelete(user)}
                          className="px-2 py-1 rounded text-xs font-medium bg-red-500/20 text-red-400 hover:bg-red-500/30 transition-colors"
                        >
                          {t('admin.delete')}
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Pagination */}
      {data && data.totalPages > 1 && (
        <div className="flex items-center justify-center gap-4">
          <button
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            disabled={page <= 1}
            className="px-4 py-2 rounded-lg text-sm bg-white/5 border border-white/10 text-slate-300 hover:bg-white/10 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          >
            {t('admin.previous')}
          </button>
          <span className="text-sm text-slate-400">
            {t('admin.page')} {page} {t('admin.of')} {data.totalPages}
          </span>
          <button
            onClick={() => setPage((p) => Math.min(data.totalPages, p + 1))}
            disabled={page >= data.totalPages}
            className="px-4 py-2 rounded-lg text-sm bg-white/5 border border-white/10 text-slate-300 hover:bg-white/10 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          >
            {t('admin.next')}
          </button>
        </div>
      )}
    </div>
  );
}
