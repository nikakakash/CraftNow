'use client';

import { useState, type FormEvent } from 'react';
import { useRouter } from 'next/navigation';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { UserRole } from '@/lib/types';
import type { AuthUser } from '@/lib/auth-context';
import { useAuth } from '@/lib/auth-context';
import { api } from '@/lib/api';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { Modal } from '@/components/ui/Modal';
import { AlertTriangle } from 'lucide-react';

export function AccountInfoSection({ user }: { user: AuthUser }) {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const router = useRouter();
  const { logout } = useAuth();

  const [showDeleteModal, setShowDeleteModal] = useState(false);
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleDelete = async (e: FormEvent) => {
    e.preventDefault();
    if (!password) return;

    setError('');
    setLoading(true);
    try {
      await api.auth.deleteAccount(password);
      logout();
      router.push('/auth/login');
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <>
      <GlassCard hover={false} className="p-6">
        <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-4">
          {t('settings.accountInfo')}
        </h2>
        <div className="flex flex-col gap-3">
          <div className="flex items-center justify-between">
            <span className="text-stone-500 dark:text-stone-400 text-sm">{t('settings.role')}</span>
            <span className="text-stone-900 dark:text-stone-100 text-sm font-medium">
              {user.role === UserRole.Customer ? t('settings.roleCustomer') : t('settings.roleCraftsman')}
            </span>
          </div>
          <div className="flex items-center justify-between">
            <span className="text-stone-500 dark:text-stone-400 text-sm">{t('settings.userId')}</span>
            <span className="text-stone-400 dark:text-stone-500 text-xs font-mono">{user.userId}</span>
          </div>
        </div>
      </GlassCard>

      {/* Danger zone */}
      <div
        className="mt-8 rounded-[14px] p-6"
        style={{
          border: '1px solid rgba(220, 38, 38, 0.25)',
          background: 'rgba(220, 38, 38, 0.03)',
        }}
      >
        <div className="flex items-start gap-3 mb-3">
          <AlertTriangle className="w-5 h-5 shrink-0 mt-0.5" style={{ color: '#dc2626' }} />
          <div>
            <h3 className="font-semibold text-sm" style={{ color: '#dc2626' }}>
              {t('settings.dangerZone')}
            </h3>
            <p className="text-sm mt-1" style={{ color: 'var(--muted)', lineHeight: 1.5 }}>
              {t('settings.deleteAccountDesc')}
            </p>
          </div>
        </div>
        <button
          onClick={() => setShowDeleteModal(true)}
          className="mt-2 px-4 py-2 rounded-lg text-sm font-medium transition-colors"
          style={{
            color: '#dc2626',
            border: '1px solid rgba(220, 38, 38, 0.3)',
            background: 'transparent',
            cursor: 'pointer',
          }}
          onMouseEnter={(e) => {
            e.currentTarget.style.background = 'rgba(220, 38, 38, 0.08)';
          }}
          onMouseLeave={(e) => {
            e.currentTarget.style.background = 'transparent';
          }}
        >
          {t('settings.deleteAccountBtn')}
        </button>
      </div>

      {/* Confirmation modal */}
      <Modal
        isOpen={showDeleteModal}
        onClose={() => {
          setShowDeleteModal(false);
          setPassword('');
          setError('');
        }}
        title={t('settings.deleteAccountTitle')}
      >
        <div className="flex flex-col gap-4">
          <div
            className="flex items-start gap-3 p-3 rounded-lg"
            style={{
              background: 'rgba(220, 38, 38, 0.06)',
              border: '1px solid rgba(220, 38, 38, 0.15)',
            }}
          >
            <AlertTriangle className="w-5 h-5 shrink-0 mt-0.5" style={{ color: '#dc2626' }} />
            <p className="text-sm" style={{ color: 'var(--ink)', lineHeight: 1.5 }}>
              {t('settings.deleteAccountWarning')}
            </p>
          </div>

          {error && (
            <div role="alert" className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
              {error}
            </div>
          )}

          <form onSubmit={handleDelete} className="flex flex-col gap-4">
            <Input
              label={t('settings.deleteAccountPasswordLabel')}
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder={t('settings.deleteAccountPasswordPlaceholder')}
              required
              minLength={1}
            />
            <div className="flex gap-3 justify-end">
              <Button
                type="button"
                variant="secondary"
                onClick={() => {
                  setShowDeleteModal(false);
                  setPassword('');
                  setError('');
                }}
              >
                {t('common.cancel')}
              </Button>
              <button
                type="submit"
                disabled={loading || !password}
                className="px-5 py-2.5 rounded-lg text-sm font-medium transition-colors disabled:opacity-50"
                style={{
                  background: '#dc2626',
                  color: '#fff',
                  border: 'none',
                  cursor: loading ? 'wait' : 'pointer',
                }}
              >
                {loading ? t('common.loading') : t('settings.deleteAccountConfirm')}
              </button>
            </div>
          </form>
        </div>
      </Modal>
    </>
  );
}
