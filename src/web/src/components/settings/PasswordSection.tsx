'use client';

import { useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

export function PasswordSection() {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [confirm, setConfirm] = useState('');
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setSuccess('');

    if (next !== confirm) { setError(t('settings.passwordMismatch')); return; }
    if (next.length < 6) { setError(t('settings.passwordTooShort')); return; }

    setLoading(true);
    try {
      await api.auth.changePassword({ currentPassword: current, newPassword: next });
      setSuccess(t('settings.passwordChanged'));
      setCurrent(''); setNext(''); setConfirm('');
      setTimeout(() => setSuccess(''), 3000);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-6">
        {t('settings.changePassword')}
      </h2>
      <form onSubmit={handleSubmit} className="flex flex-col gap-5">
        <Input label={t('settings.currentPassword')} type="password"
          value={current} onChange={(e) => setCurrent(e.target.value)} required />
        <Input label={t('settings.newPassword')} type="password"
          value={next} onChange={(e) => setNext(e.target.value)} required />
        <Input label={t('settings.confirmPassword')} type="password"
          value={confirm} onChange={(e) => setConfirm(e.target.value)} required />

        {error && (
          <div role="alert" className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
            {error}
          </div>
        )}
        {success && (
          <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm">
            {success}
          </div>
        )}

        <Button type="submit" variant="primary" className="w-full" loading={loading} disabled={loading}>
          {t('settings.changePasswordBtn')}
        </Button>
      </form>
    </GlassCard>
  );
}
