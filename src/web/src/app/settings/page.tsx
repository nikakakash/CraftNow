'use client';

import { useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { UserRole, TradeType } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { ProfileSection } from '@/components/settings/ProfileSection';
import { PortfolioSection } from '@/components/settings/PortfolioSection';
import { VerificationSection } from '@/components/settings/VerificationSection';
import { ScheduleSection } from '@/components/settings/ScheduleSection';
import { ServiceLocationSection } from '@/components/settings/ServiceLocationSection';
import { PasswordSection } from '@/components/settings/PasswordSection';
import { AccountInfoSection } from '@/components/settings/AccountInfoSection';

interface CraftsmanHydration {
  bio?: string;
  city?: string;
  phone?: string;
  trades?: TradeType[];
  availabilityNote?: string;
  portfolioUrls?: string[];
  availabilitySchedule?: string;
  /** Null/undefined when the craftsman hasn't set a rate yet. */
  hourlyRate?: number | null;
  /** "Accepting new work" flag. Defaults to true on new accounts. */
  isAvailable?: boolean;
}

/**
 * Settings orchestrator: redirects unauthenticated users, fetches the craftsman-only
 * profile + verification-status, then delegates each panel to its own section
 * component. Any cross-section state (portfolio URLs) is lifted to this page so
 * ProfileSection.save can include the current portfolio in its PATCH payload.
 */
export default function SettingsPage() {
  const router = useRouter();
  const { user, isLoading: authLoading, updateProfilePhoto } = useAuth();
  const { t } = useLanguage();

  const [hydration, setHydration] = useState<CraftsmanHydration | undefined>();
  const [portfolioUrls, setPortfolioUrls] = useState<string[]>([]);
  const [verificationStatus, setVerificationStatus] = useState<string>('None');
  const [verificationDeniedReason, setVerificationDeniedReason] = useState<string | undefined>();

  useEffect(() => {
    if (!authLoading && !user) router.push('/auth/login?redirect=/settings');
  }, [user, authLoading, router]);

  useEffect(() => {
    if (!user || user.role !== UserRole.Craftsman) return;

    api.craftsmen.get(user.userId).then((profile) => {
      const next: CraftsmanHydration = {
        bio: profile.bio,
        city: profile.city,
        phone: profile.phoneNumber,
        trades: profile.trades,
        availabilityNote: profile.availabilityNote,
        portfolioUrls: profile.portfolioUrls,
        availabilitySchedule: profile.availabilitySchedule,
        hourlyRate: profile.hourlyRate,
        isAvailable: profile.isAvailable,
      };
      setHydration(next);
      if (profile.portfolioUrls) setPortfolioUrls(profile.portfolioUrls);
    }).catch(() => {});

    api.admin.getUser(user.userId).then((adminUser) => {
      if (adminUser.verificationStatus) setVerificationStatus(adminUser.verificationStatus);
      if (adminUser.verificationDeniedReason) setVerificationDeniedReason(adminUser.verificationDeniedReason);
    }).catch(() => {});
  }, [user]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }
  if (!user) return null;

  const isCraftsman = user.role === UserRole.Craftsman;

  return (
    <div className="min-h-screen py-8 px-4 max-w-2xl mx-auto">
      <h1 className="text-3xl font-bold mb-2 text-stone-900 dark:text-stone-100 font-extrabold animate-fade-in">
        {t('settings.title')}
      </h1>
      <p className="text-stone-500 dark:text-stone-400 mb-8 animate-fade-in">
        {t('settings.subtitle')}
      </p>

      <ProfileSection
        user={user}
        onPhotoUpdated={updateProfilePhoto}
        craftsmanHydration={hydration}
        portfolioUrls={portfolioUrls}
      />

      {isCraftsman && (
        <>
          <PortfolioSection urls={portfolioUrls} onChange={setPortfolioUrls} />
          <VerificationSection
            status={verificationStatus}
            deniedReason={verificationDeniedReason}
            onStatusChange={setVerificationStatus}
          />
          <ScheduleSection scheduleJson={hydration?.availabilitySchedule} />
          <ServiceLocationSection />
        </>
      )}

      <PasswordSection />
      <AccountInfoSection user={user} />
    </div>
  );
}
