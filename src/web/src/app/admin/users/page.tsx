'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { imageUrl } from '@/lib/utils';
import type { AdminUserDto, PaginatedResponse } from '@/lib/types';
import { ShortId } from '@/components/admin/ShortId';
import { Pagination } from '@/components/admin/Pagination';
import { ExportButton } from '@/components/admin/ExportButton';
import { ErrorBanner } from '@/components/admin/ErrorBanner';
import { exportToCsv } from '@/lib/csv-export';

export default function AdminUsersPage() {
  const { t } = useLanguage();
  const router = useRouter();
  const [data, setData] = useState<PaginatedResponse<AdminUserDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [page, setPage] = useState(1);
  const [exporting, setExporting] = useState(false);
  const pageSize = 15;

  const fetchUsers = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.admin.users({
        role: roleFilter || undefined,
        search: search || undefined,
        page,
        pageSize,
      });
      setData(res);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load users');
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
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
    }
  };

  const handleVerify = async (user: AdminUserDto) => {
    if (user.isVerified) {
      if (!window.confirm(t('admin.confirmRevoke'))) return;
    }
    try {
      await api.admin.updateUser(user.id, { isVerified: !user.isVerified });
      fetchUsers();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
    }
  };

  const handleDelete = async (user: AdminUserDto) => {
    if (!window.confirm(t('admin.confirmDelete'))) return;
    try {
      await api.admin.deleteUser(user.id);
      fetchUsers();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Operation failed');
    }
  };

  const handleExport = async () => {
    setExporting(true);
    try {
      await exportToCsv(
        (p, ps) => api.admin.users({ role: roleFilter || undefined, search: search || undefined, page: p, pageSize: ps }),
        [
          { header: 'ID', accessor: (u) => u.id },
          { header: t('admin.name'), accessor: (u) => u.fullName },
          { header: t('admin.email'), accessor: (u) => u.email },
          { header: t('admin.phone'), accessor: (u) => u.phoneNumber },
          { header: t('admin.role'), accessor: (u) => u.role },
          { header: t('admin.status'), accessor: (u) => u.isBanned ? 'Banned' : 'Active' },
          { header: t('admin.verified'), accessor: (u) => u.isVerified ? 'Yes' : 'No' },
          { header: t('admin.joined'), accessor: (u) => u.createdAt },
        ],
        `users-${new Date().toISOString().slice(0, 10)}.csv`,
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Export failed');
    } finally {
      setExporting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100">{t('admin.users')}</h1>
        <ExportButton exporting={exporting} onClick={handleExport} />
      </div>

      <ErrorBanner message={error} />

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
          className="flex-1 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 placeholder-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500/50"
        />
        <select
          value={roleFilter}
          onChange={(e) => {
            setRoleFilter(e.target.value);
            setPage(1);
          }}
          className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500/50"
        >
          <option value="">{t('admin.allRoles')}</option>
          <option value="Customer">{t('admin.customer')}</option>
          <option value="Craftsman">{t('admin.craftsman')}</option>
        </select>
      </div>

      {/* Table */}
      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none overflow-hidden">
        {loading ? (
          <div className="flex justify-center py-16">
            <div className="animate-spin rounded-full h-10 w-10 border-t-2 border-amber-500" />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="text-center py-16 text-stone-500 dark:text-stone-400">{t('admin.noData')}</div>
        ) : (
          <div className="overflow-x-auto table-scroll-hint">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400">
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.id')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.name')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden md:table-cell">{t('admin.email')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.phone')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.role')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.status')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden sm:table-cell">{t('admin.verified')}</th>
                  <th className="text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 hidden lg:table-cell">{t('admin.joined')}</th>
                  <th className="text-right py-3 px-4 bg-stone-50 dark:bg-stone-800">{t('admin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((user) => (
                  <tr
                    key={user.id}
                    onClick={() => router.push(`/admin/users/${user.id}`)}
                    className="border-b border-stone-200 dark:border-stone-700 hover:bg-stone-50 dark:hover:bg-stone-800 cursor-pointer transition-colors"
                  >
                    <td className="py-3 px-4"><ShortId id={user.id} /></td>
                    <td className="py-3 px-4">
                      <div className="flex items-center gap-2">
                        {user.profilePhotoUrl ? (
                          // D3: route through imageUrl() to enforce the H9
                          // scheme guard client-side too. Server [SafeUrl]
                          // already rejects javascript:/data: on write; this
                          // is belt-and-braces for any legacy row or bypass.
                          <img
                            src={imageUrl(user.profilePhotoUrl)}
                            alt=""
                            className="w-8 h-8 rounded-full object-cover"
                          />
                        ) : (
                          <div className="w-8 h-8 rounded-full bg-amber-50 dark:bg-amber-500/10 flex items-center justify-center text-amber-600 dark:text-amber-400 text-xs font-bold">
                            {user.fullName.charAt(0)}
                          </div>
                        )}
                        <span className="text-stone-900 dark:text-stone-100 font-medium">{user.fullName}</span>
                      </div>
                    </td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden md:table-cell">{user.email}</td>
                    <td className="py-3 px-4 text-stone-700 dark:text-stone-300 hidden lg:table-cell">{user.phoneNumber}</td>
                    <td className="py-3 px-4">
                      <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-amber-50 dark:bg-amber-500/10 text-amber-600 dark:text-amber-400">
                        {user.role}
                      </span>
                    </td>
                    <td className="py-3 px-4">
                      {user.isBanned ? (
                        <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400">
                          {t('admin.banned')}
                        </span>
                      ) : (
                        <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400">
                          {t('admin.active')}
                        </span>
                      )}
                    </td>
                    <td className="py-3 px-4 hidden sm:table-cell">
                      {user.isVerified ? (
                        <span className="text-green-600 dark:text-green-400 text-lg" title={t('admin.verified')}>&#10003;</span>
                      ) : (
                        <span className="text-stone-400 dark:text-stone-500 text-lg">&#8212;</span>
                      )}
                    </td>
                    <td className="py-3 px-4 text-stone-500 dark:text-stone-400 hidden lg:table-cell">
                      {new Date(user.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right" onClick={(e) => e.stopPropagation()}>
                      <div className="flex items-center justify-end gap-1">
                        <button
                          onClick={() => handleBan(user)}
                          className={`px-2 py-1 rounded text-xs font-medium transition-colors ${
                            user.isBanned
                              ? 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400 hover:bg-green-100 dark:hover:bg-green-500/20'
                              : 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20'
                          }`}
                        >
                          {user.isBanned ? t('admin.unban') : t('admin.ban')}
                        </button>
                        <button
                          onClick={() => handleVerify(user)}
                          className={`px-2 py-1 rounded text-xs font-medium transition-colors ${
                            user.isVerified
                              ? 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20'
                              : 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400 hover:bg-green-100 dark:hover:bg-green-500/20'
                          }`}
                        >
                          {user.isVerified ? t('admin.revokeVerification') : t('admin.verify')}
                        </button>
                        <button
                          onClick={() => handleDelete(user)}
                          className="px-2 py-1 rounded text-xs font-medium bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-500/20 transition-colors"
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

      {data && <Pagination page={page} totalPages={data.totalPages} onPageChange={setPage} />}
    </div>
  );
}
