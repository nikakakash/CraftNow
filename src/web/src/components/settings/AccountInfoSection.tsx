'use client';

import { useLanguage } from '@/lib/i18n';
import { UserRole } from '@/lib/types';
import type { AuthUser } from '@/lib/auth-context';
import { GlassCard } from '@/components/ui/GlassCard';

export function AccountInfoSection({ user }: { user: AuthUser }) {
  const { t } = useLanguage();

  return (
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
  );
}
