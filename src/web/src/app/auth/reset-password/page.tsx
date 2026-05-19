'use client';

import { Suspense, useState, type FormEvent } from 'react';
import { useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { CheckCircle2 } from 'lucide-react';

function ResetPasswordForm() {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const searchParams = useSearchParams();

  const email = searchParams.get('email') ?? '';
  const token = searchParams.get('token') ?? '';

  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');

    if (newPassword !== confirmPassword) {
      setError(t('resetPassword.passwordMismatch'));
      return;
    }

    if (!email || !token) {
      setError(t('resetPassword.invalidLink'));
      return;
    }

    setLoading(true);
    try {
      await api.auth.resetPassword({ email, token, newPassword });
      setSuccess(true);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center px-4">
      <GlassCard className="max-w-md w-full p-8">
        {success ? (
          <div className="text-center py-4">
            <CheckCircle2
              className="w-12 h-12 mx-auto mb-4"
              style={{ color: 'var(--accent)' }}
            />
            <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100 mb-3">
              {t('resetPassword.title')}
            </h1>
            <p className="text-sm mb-6" style={{ color: 'var(--muted)' }}>
              {t('resetPassword.success')}
            </p>
            <Link
              href="/auth/login"
              className="btn btn-primary inline-block"
              style={{ padding: '10px 24px', fontSize: 14 }}
            >
              {t('resetPassword.goToLogin')}
            </Link>
          </div>
        ) : (
          <>
            <h1 className="text-3xl font-extrabold text-stone-900 dark:text-stone-100 mb-2">
              {t('resetPassword.title')}
            </h1>
            <p className="text-stone-500 dark:text-stone-400 mb-6">
              {t('resetPassword.subtitle')}
            </p>

            {error && (
              <div role="alert" className="mb-4 p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
                {error}
              </div>
            )}

            <form onSubmit={handleSubmit} className="flex flex-col gap-4">
              <Input
                label={t('resetPassword.newPassword')}
                type="password"
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                placeholder={t('resetPassword.newPasswordPlaceholder')}
                required
                minLength={8}
              />
              <Input
                label={t('resetPassword.confirmPassword')}
                type="password"
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
                placeholder={t('resetPassword.confirmPasswordPlaceholder')}
                required
                minLength={8}
              />
              <Button type="submit" variant="primary" className="w-full" disabled={loading}>
                {loading ? t('common.loading') : t('resetPassword.submit')}
              </Button>
            </form>
          </>
        )}
      </GlassCard>
    </div>
  );
}

export default function ResetPasswordPage() {
  return (
    <Suspense>
      <ResetPasswordForm />
    </Suspense>
  );
}
