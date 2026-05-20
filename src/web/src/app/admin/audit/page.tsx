'use client';

import { useCallback, useEffect, useState } from 'react';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { AuditEntryDto, PaginatedResponse } from '@/lib/types';
import { ShortId } from '@/components/admin/ShortId';

export default function AdminAuditPage() {
  const { t, locale } = useLanguage();
  const [data, setData] = useState<PaginatedResponse<AuditEntryDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const pageSize = 25;

  const fetchAudit = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.admin.audit({ page, pageSize });
      setData(res);
    } catch {
      // ignore — display empty state
    } finally {
      setLoading(false);
    }
  }, [page]);

  useEffect(() => {
    fetchAudit();
  }, [fetchAudit]);

  const totalPages = data?.totalPages ?? 1;
  const items = data?.items ?? [];

  return (
    <div className="space-y-6">
      <header>
        <h1 className="text-2xl md:text-3xl font-bold text-stone-900 dark:text-stone-100">
          {t('admin.auditTitle')}
        </h1>
      </header>

      <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none overflow-hidden">
        <div className="overflow-x-auto table-scroll-hint">
          <table className="w-full text-sm">
            <thead className="bg-stone-50 dark:bg-stone-900/50 text-xs uppercase text-stone-500 dark:text-stone-400">
              <tr>
                <th className="px-4 py-3 text-left font-medium">{t('admin.id')}</th>
                <th className="px-4 py-3 text-left font-medium">{t('admin.auditTime')}</th>
                <th className="px-4 py-3 text-left font-medium">{t('admin.auditAdmin')}</th>
                <th className="px-4 py-3 text-left font-medium">{t('admin.auditAction')}</th>
                <th className="px-4 py-3 text-left font-medium">{t('admin.auditTarget')}</th>
                <th className="px-4 py-3 text-left font-medium">{t('admin.auditIp')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#e8e2d6] dark:divide-stone-800">
              {loading && (
                <tr>
                  <td colSpan={6} className="px-4 py-8 text-center text-stone-500">
                    {t('common.loading')}
                  </td>
                </tr>
              )}
              {!loading && items.length === 0 && (
                <tr>
                  <td colSpan={6} className="px-4 py-8 text-center text-stone-500">
                    {t('admin.auditEmpty')}
                  </td>
                </tr>
              )}
              {!loading && items.map((row) => (
                <tr key={row.id} className="text-stone-800 dark:text-stone-200">
                  <td className="px-4 py-3"><ShortId id={row.id} /></td>
                  <td className="px-4 py-3 whitespace-nowrap">
                    {new Date(row.createdAt).toLocaleString(locale === 'ka' ? 'ka-GE' : 'en-US')}
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap">{row.adminEmail || row.adminId}</td>
                  <td className="px-4 py-3 whitespace-nowrap font-mono text-xs">{row.action}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-col">
                      <span className="text-xs text-stone-500">{row.targetType}</span>
                      <span className="font-mono text-xs break-all">
                        {row.targetId ?? '—'}
                      </span>
                      {row.details && (
                        <span className="text-xs text-stone-500 mt-1">{row.details}</span>
                      )}
                    </div>
                  </td>
                  <td className="px-4 py-3 font-mono text-xs text-stone-500">{row.ip ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {totalPages > 1 && (
          <div className="flex items-center justify-between px-4 py-3 border-t border-[#e8e2d6] dark:border-stone-800 text-sm">
            <span className="text-stone-500">
              {t('admin.page')} {page} {t('admin.of')} {totalPages}
            </span>
            <div className="flex gap-2">
              <button
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                disabled={page <= 1}
                className="px-3 py-1.5 rounded-lg border border-[#e8e2d6] dark:border-stone-700 disabled:opacity-50"
              >
                &larr;
              </button>
              <button
                onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                disabled={page >= totalPages}
                className="px-3 py-1.5 rounded-lg border border-[#e8e2d6] dark:border-stone-700 disabled:opacity-50"
              >
                &rarr;
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
