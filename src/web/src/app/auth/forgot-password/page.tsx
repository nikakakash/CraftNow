'use client';

import { useState, type FormEvent } from 'react';
import Link from 'next/link';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { ArrowLeft, CheckCircle2 } from 'lucide-react';

export default function ForgotPasswordPage() {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();

  const [email, setEmail] = useState('');
  const [loading, setLoading] = useState(false);
  const [sent, setSent] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      await api.auth.forgotPassword(email);
      setSent(true);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center px-4">
      <GlassCard className="max-w-md w-full p-8">
        {sent ? (
          <div className="text-center py-4">
            <CheckCircle2
              className="w-12 h-12 mx-auto mb-4"
              style={{ color: 'var(--accent)' }}
            />
            <h1 className="text-2xl font-bold text-stone-900 dark:text-stone-100 mb-3">
              {t('forgotPassword.title')}
            </h1>
            <p className="text-sm mb-6" style={{ color: 'var(--muted)' }}>
              {t('forgotPassword.success')}
            </p>
            <Link
              href="/auth/login"
              className="btn btn-primary inline-flex items-center gap-2"
              style={{ padding: '10px 24px', fontSize: 14 }}
            >
              <ArrowLeft className="w-4 h-4" />
              {t('forgotPassword.backToLogin')}
            </Link>
          </div>
        ) : (
          <>
            <h1 className="text-3xl font-extrabold text-stone-900 dark:text-stone-100 mb-2">
              {t('forgotPassword.title')}
            </h1>
            <p className="text-stone-500 dark:text-stone-400 mb-6">
              {t('forgotPassword.subtitle')}
            </p>

            {error && (
              <div role="alert" className="mb-4 p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
                {error}
              </div>
            )}

            <form onSubmit={handleSubmit} className="flex flex-col gap-4">
              <Input
                label={t('forgotPassword.email')}
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder={t('forgotPassword.emailPlaceholder')}
                required
              />
              <Button type="submit" variant="primary" className="w-full" disabled={loading}>
                {loading ? t('common.loading') : t('forgotPassword.submit')}
              </Button>
            </form>

            <div className="mt-6 text-center">
              <Link
                href="/auth/login"
                className="text-sm inline-flex items-center gap-1 hover:underline transition-colors"
                style={{ color: 'var(--muted)' }}
              >
                <ArrowLeft className="w-3.5 h-3.5" />
                {t('forgotPassword.backToLogin')}
              </Link>
            </div>
          </>
        )}
      </GlassCard>
    </div>
  );
}
