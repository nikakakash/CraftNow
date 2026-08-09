'use client';

import { useState, useEffect } from 'react';
import { api } from '@/lib/api';
import { AdminUserDto, TradeType } from '@/lib/types';
import { useLanguage } from '@/lib/i18n';
import { TRADE_KEYS } from '@/lib/constants';
import { imageUrl } from '@/lib/utils';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { X } from 'lucide-react';

export default function AdminVerificationsPage() {
  const { t } = useLanguage();
  const [users, setUsers] = useState<AdminUserDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [denyingId, setDenyingId] = useState<string | null>(null);
  const [denyReason, setDenyReason] = useState('');
  const [actionLoading, setActionLoading] = useState<string | null>(null);
  const [lightboxUrl, setLightboxUrl] = useState<string | null>(null);

  const fetchVerifications = async () => {
    setLoading(true);
    try {
      const data = await api.admin.verifications({ pageSize: 50 });
      setUsers(data.items);
    } catch {
      setUsers([]);
    }
    setLoading(false);
  };

  useEffect(() => {
    fetchVerifications();
  }, []);

  const handleApprove = async (userId: string) => {
    setActionLoading(userId);
    try {
      await api.admin.verifyDecision(userId, { approved: true });
      await fetchVerifications();
    } catch { /* ignore */ }
    setActionLoading(null);
  };

  const handleDeny = async (userId: string) => {
    if (!denyReason.trim()) return;
    setActionLoading(userId);
    try {
      await api.admin.verifyDecision(userId, { approved: false, reason: denyReason });
      setDenyingId(null);
      setDenyReason('');
      await fetchVerifications();
    } catch { /* ignore */ }
    setActionLoading(null);
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center py-20">
        <Spinner size="lg" />
      </div>
    );
  }

  return (
    <div>
      <h1 className="text-2xl font-bold mb-6 dark:text-stone-100">{t('admin.verifications')}</h1>

      {users.length === 0 ? (
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-8 text-center">
          <p className="text-stone-500 dark:text-stone-400">{t('admin.noVerifications')}</p>
        </div>
      ) : (
        <div className="flex flex-col gap-4">
          {users.map((user) => (
            <div key={user.id} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-5">
              <div className="flex flex-col gap-4">
                {/* User info */}
                <div className="flex-1 min-w-0">
                  <h3 className="text-stone-900 dark:text-stone-100 font-semibold">{user.fullName}</h3>
                  <p className="text-stone-500 dark:text-stone-400 text-sm">{user.phoneNumber}</p>
                  {user.email && (
                    <p className="text-stone-500 dark:text-stone-400 text-sm">{user.email}</p>
                  )}
                  <div className="flex flex-wrap gap-1.5 mt-2">
                    {user.trades.map((trade) => (
                      <span
                        key={trade}
                        className="px-2 py-0.5 bg-stone-100 dark:bg-stone-800 border border-stone-200 dark:border-stone-700 rounded-md text-xs text-stone-500 dark:text-stone-400"
                      >
                        {t(`trades.${TRADE_KEYS[trade as unknown as TradeType]}`)}
                      </span>
                    ))}
                  </div>
                </div>

                {/* Bio */}
                {user.bio && (
                  <div className="w-full">
                    <p className="text-xs font-medium text-stone-400 dark:text-stone-500 uppercase tracking-wider mb-1">{t('admin.bio')}</p>
                    <p className="text-stone-700 dark:text-stone-300 text-sm leading-relaxed ugc-text">{user.bio}</p>
                  </div>
                )}

                {/* Past work photos */}
                {user.portfolioUrls && user.portfolioUrls.length > 0 && (
                  <div className="w-full">
                    <p className="text-xs font-medium text-stone-400 dark:text-stone-500 uppercase tracking-wider mb-2">{t('admin.pastWork')}</p>
                    <div className="grid grid-cols-4 sm:grid-cols-5 gap-2">
                      {user.portfolioUrls.map((url, i) => (
                        <button
                          key={i}
                          type="button"
                          onClick={() => setLightboxUrl(imageUrl(url))}
                          className="aspect-square rounded-lg overflow-hidden border border-stone-200 dark:border-stone-700 hover:opacity-80 transition-opacity cursor-zoom-in"
                        >
                          <img
                            src={imageUrl(url)}
                            alt={`${t('admin.pastWork')} ${i + 1}`}
                            className="w-full h-full object-cover"
                          />
                        </button>
                      ))}
                    </div>
                  </div>
                )}

                {/* Document link */}
                {user.verificationDocumentUrl && (
                  <a
                    href={imageUrl(user.verificationDocumentUrl)}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-amber-600 dark:text-amber-400 hover:text-amber-700 text-sm font-medium transition-colors shrink-0"
                  >
                    {t('admin.viewDocument')}
                  </a>
                )}

                {/* Actions */}
                <div className="flex flex-wrap gap-2">
                  <Button
                    variant="primary"
                    size="sm"
                    className="bg-green-50 text-green-600 border-green-200 hover:bg-green-100"
                    loading={actionLoading === user.id}
                    onClick={() => handleApprove(user.id)}
                  >
                    {t('admin.approve')}
                  </Button>
                  <Button
                    variant="secondary"
                    size="sm"
                    className="bg-red-50 text-red-600 border-red-200 hover:bg-red-100"
                    onClick={() => setDenyingId(denyingId === user.id ? null : user.id)}
                  >
                    {t('admin.deny')}
                  </Button>
                </div>
              </div>

              {/* Deny reason textarea */}
              {denyingId === user.id && (
                <div className="mt-4 flex flex-col gap-3">
                  <textarea
                    value={denyReason}
                    onChange={(e) => setDenyReason(e.target.value)}
                    placeholder={t('admin.denyReason')}
                    className="w-full bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-3 py-2 text-sm text-stone-900 dark:text-stone-100 placeholder-stone-400 dark:placeholder:text-stone-500 focus:border-amber-500/50 focus:outline-none resize-none"
                    rows={3}
                  />
                  <Button
                    variant="primary"
                    size="sm"
                    className="bg-red-50 text-red-600 border-red-200 hover:bg-red-100 self-start"
                    loading={actionLoading === user.id}
                    disabled={!denyReason.trim()}
                    onClick={() => handleDeny(user.id)}
                  >
                    {t('admin.deny')}
                  </Button>
                </div>
              )}
            </div>
          ))}
        </div>
      )}

      {/* Lightbox overlay */}
      {lightboxUrl && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/80 backdrop-blur-sm p-4"
          onClick={() => setLightboxUrl(null)}
        >
          <button
            type="button"
            onClick={() => setLightboxUrl(null)}
            className="absolute top-4 right-4 text-white/80 hover:text-white transition-colors z-10"
          >
            <X size={28} />
          </button>
          <img
            src={lightboxUrl}
            alt={t('admin.pastWork')}
            className="max-w-full max-h-[90vh] object-contain rounded-lg shadow-2xl"
            onClick={(e) => e.stopPropagation()}
          />
        </div>
      )}
    </div>
  );
}
