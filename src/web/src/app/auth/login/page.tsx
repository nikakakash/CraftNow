'use client';

import { Suspense, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { safeRedirect } from '@/lib/utils';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

function LoginForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { login } = useAuth();
  const { t } = useLanguage();
  const errMsg = useErrorMessage();

  const [phoneOrEmail, setPhoneOrEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  // Contextual subtitle: when the post-login destination is the credits tab
  // (e.g. arriving from the pricing page's "buy coins" CTA), tell the user why
  // they're being asked to sign in.
  const coinsIntent = (searchParams.get('redirect') ?? '').includes('tab=credits');

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await login({ phoneOrEmail, password });
      // H8: `safeRedirect` strips anything that isn't a same-origin relative
      // path — blocks open-redirect attacks via `?redirect=https://evil.com`.
      const redirect = safeRedirect(searchParams.get('redirect'), '/dashboard');
      router.push(redirect);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center px-4">
      <GlassCard className="max-w-md w-full p-8">
        <h1 className="text-3xl font-extrabold text-stone-900 dark:text-stone-100 mb-2">{t('login.title')}</h1>
        <p className="text-stone-500 dark:text-stone-400 mb-6">
          {coinsIntent ? t('login.coinsPrompt') : t('login.subtitle')}
        </p>

        {error && (
          <div role="alert" className="mb-4 p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          <Input
            label={t('login.phoneOrEmail')}
            value={phoneOrEmail}
            onChange={(e) => setPhoneOrEmail(e.target.value)}
            placeholder={t('login.phoneOrEmailPlaceholder')}
            required
          />
          <Input
            label={t('login.password')}
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder={t('login.passwordPlaceholder')}
            required
          />
          <Button type="submit" variant="primary" className="w-full" disabled={loading}>
            {loading ? t('common.loading') : t('login.submit')}
          </Button>
        </form>

        <div className="mt-4 text-center">
          <Link
            href="/auth/forgot-password"
            className="text-sm hover:underline transition-colors"
            style={{ color: 'var(--muted)' }}
          >
            {t('login.forgotPassword')}
          </Link>
        </div>

        <p className="mt-4 text-center text-sm text-stone-500 dark:text-stone-400">
          {t('login.noAccount')}{' '}
          <Link
            href={`/auth/register${searchParams.get('role') ? `?role=${searchParams.get('role')}` : ''}`}
            className="text-amber-600 dark:text-amber-400 hover:text-amber-500 transition-colors"
          >
            {t('nav.register')}
          </Link>
        </p>
      </GlassCard>
    </div>
  );
}

export default function LoginPage() {
  return (
    <Suspense>
      <LoginForm />
    </Suspense>
  );
}
