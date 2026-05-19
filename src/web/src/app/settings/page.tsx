'use client';

import { useEffect, useMemo, useState } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { UserRole, TradeType } from '@/lib/types';
import { Kicker } from '@/components/editorial/Kicker';
import { Spinner } from '@/components/ui/Spinner';
import { ProfileSection } from '@/components/settings/ProfileSection';
import { PortfolioSection } from '@/components/settings/PortfolioSection';
import { VerificationSection } from '@/components/settings/VerificationSection';
import { ScheduleSection } from '@/components/settings/ScheduleSection';
import { ServiceLocationSection } from '@/components/settings/ServiceLocationSection';
import { PasswordSection } from '@/components/settings/PasswordSection';
import { AccountInfoSection } from '@/components/settings/AccountInfoSection';

// ---------------------------------------------------------------------------
// Types
// ---------------------------------------------------------------------------
interface CraftsmanHydration {
  bio?: string;
  city?: string;
  phone?: string;
  trades?: TradeType[];
  availabilityNote?: string;
  portfolioUrls?: string[];
  availabilitySchedule?: string;
  hourlyRate?: number | null;
  isAvailable?: boolean;
}

interface SectionDef {
  id: string;
  num: string;
  labelKey: string;
}

// ---------------------------------------------------------------------------
// Editorial section wrapper — italic accent number + serif title
// ---------------------------------------------------------------------------
function FormBlock({
  id,
  num,
  title,
  children,
}: {
  id: string;
  num: string;
  title: string;
  children: React.ReactNode;
}) {
  return (
    <section id={id} style={{ scrollMarginTop: 96 }}>
      <div
        className="flex gap-7 items-start mb-8 pb-5"
        style={{ borderBottom: '1px solid var(--line-soft)' }}
      >
        <span
          className="serif shrink-0"
          style={{
            fontSize: 36,
            lineHeight: 0.9,
            letterSpacing: '-0.03em',
            color: 'var(--accent)',
            fontStyle: 'italic',
          }}
        >
          {num}
        </span>
        <h2
          className="serif"
          style={{
            fontSize: 'clamp(28px, 3vw, 36px)',
            lineHeight: 1,
            margin: 0,
            letterSpacing: '-0.02em',
            fontWeight: 400,
            color: 'var(--ink)',
          }}
        >
          {title}
        </h2>
      </div>
      {children}
    </section>
  );
}

// ---------------------------------------------------------------------------
// Sidebar nav
// ---------------------------------------------------------------------------
function SidebarNav({
  sections,
  activeSection,
  onNavigate,
  indexLabel,
}: {
  sections: SectionDef[];
  activeSection: string;
  onNavigate: (id: string) => void;
  indexLabel: string;
}) {
  return (
    <nav className="sticky hidden lg:block" style={{ top: 96 }}>
      <Kicker>{indexLabel}</Kicker>
      <ol
        className="list-none p-0 m-0 flex flex-col gap-0.5"
        style={{ marginTop: 20 }}
      >
        {sections.map((s) => {
          const active = activeSection === s.id;
          return (
            <li key={s.id}>
              <a
                href={`#${s.id}`}
                onClick={(e) => {
                  e.preventDefault();
                  onNavigate(s.id);
                  document
                    .getElementById(s.id)
                    ?.scrollIntoView({ behavior: 'smooth', block: 'start' });
                }}
                className="grid items-baseline no-underline"
                style={{
                  gridTemplateColumns: '28px 1fr',
                  padding: '10px 0',
                  borderBottom: '1px solid var(--line-soft)',
                  cursor: 'pointer',
                  color: 'var(--ink)',
                  opacity: active ? 1 : 0.55,
                  transition: 'opacity 0.25s',
                  textDecoration: 'none',
                }}
                onMouseEnter={(e) => {
                  (e.currentTarget as HTMLElement).style.opacity = '1';
                }}
                onMouseLeave={(e) => {
                  (e.currentTarget as HTMLElement).style.opacity = active
                    ? '1'
                    : '0.55';
                }}
              >
                <span
                  className="font-mono"
                  style={{ fontSize: 10, letterSpacing: '0.06em' }}
                >
                  {s.num}
                </span>
                <span
                  style={{
                    fontSize: 14,
                    fontWeight: active ? 600 : 400,
                  }}
                >
                  {s.labelKey}
                  {active && (
                    <span
                      style={{ marginLeft: 8, color: 'var(--accent)' }}
                    >
                      &larr;
                    </span>
                  )}
                </span>
              </a>
            </li>
          );
        })}
      </ol>
    </nav>
  );
}

// ---------------------------------------------------------------------------
// Profile completeness card
// ---------------------------------------------------------------------------
function CompletenessCard({
  pct,
  hint,
  label,
}: {
  pct: number;
  hint: string;
  label: string;
}) {
  return (
    <div
      style={{
        border: '1px solid var(--line-soft)',
        padding: 24,
        borderRadius: 14,
        background: 'var(--paper-warm)',
      }}
    >
      <Kicker>{label}</Kicker>
      <div
        className="flex items-baseline gap-2"
        style={{ marginTop: 14, marginBottom: 12 }}
      >
        <span
          className="serif"
          style={{ fontSize: 44, lineHeight: 1, letterSpacing: '-0.03em' }}
        >
          {pct}
        </span>
        <span style={{ fontSize: 24, opacity: 0.4 }}>%</span>
      </div>
      <div
        style={{
          height: 3,
          background: 'var(--line-soft)',
          borderRadius: 2,
          overflow: 'hidden',
          marginBottom: 14,
        }}
      >
        <div
          style={{
            height: '100%',
            width: `${pct}%`,
            background: 'var(--accent)',
            transition: 'width 0.5s ease',
          }}
        />
      </div>
      <div
        className="font-mono uppercase"
        style={{
          fontSize: 10,
          opacity: 0.55,
          letterSpacing: '0.08em',
        }}
      >
        {hint}
      </div>
    </div>
  );
}

// ---------------------------------------------------------------------------
// Main page
// ---------------------------------------------------------------------------
export default function SettingsPage() {
  const router = useRouter();
  const { user, isLoading: authLoading, updateProfilePhoto, updateUser } = useAuth();
  const { t } = useLanguage();

  const [hydration, setHydration] = useState<CraftsmanHydration | undefined>();
  const [portfolioUrls, setPortfolioUrls] = useState<string[]>([]);
  const [verificationStatus, setVerificationStatus] = useState<string>('None');
  const [verificationDeniedReason, setVerificationDeniedReason] = useState<
    string | undefined
  >();
  const [activeSection, setActiveSection] = useState('profile');

  useEffect(() => {
    if (!authLoading && !user) router.push('/auth/login?redirect=/settings');
  }, [user, authLoading, router]);

  useEffect(() => {
    if (!user || user.role !== UserRole.Craftsman) return;

    api.craftsmen
      .get(user.userId)
      .then((profile) => {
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
      })
      .catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });

    api.admin
      .getUser(user.userId)
      .then((adminUser) => {
        if (adminUser.verificationStatus)
          setVerificationStatus(adminUser.verificationStatus);
        if (adminUser.verificationDeniedReason)
          setVerificationDeniedReason(adminUser.verificationDeniedReason);
      })
      .catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });
  }, [user]);

  // Compute profile completeness
  const completeness = useMemo(() => {
    if (!user) return 0;
    let filled = 0;
    let total = 0;

    // Common fields
    total += 2; // name, photo
    if (user.fullName) filled++;
    if (user.profilePhotoUrl) filled++;

    if (user.role === UserRole.Craftsman && hydration) {
      total += 4; // bio, trades, portfolio, city
      if (hydration.bio) filled++;
      if (hydration.trades && hydration.trades.length > 0) filled++;
      if (portfolioUrls.length > 0) filled++;
      if (hydration.city) filled++;
    }

    return total > 0 ? Math.round((filled / total) * 100) : 0;
  }, [user, hydration, portfolioUrls]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }
  if (!user) return null;

  const isCraftsman = user.role === UserRole.Craftsman;

  // Build section list for sidebar
  const sections: SectionDef[] = isCraftsman
    ? [
        { id: 'profile', num: '01', labelKey: t('settings.sectionProfile') },
        {
          id: 'portfolio',
          num: '02',
          labelKey: t('settings.sectionPortfolio'),
        },
        {
          id: 'verification',
          num: '03',
          labelKey: t('settings.sectionVerification'),
        },
        {
          id: 'schedule',
          num: '04',
          labelKey: t('settings.sectionSchedule'),
        },
        { id: 'map', num: '05', labelKey: t('settings.sectionMap') },
        {
          id: 'password',
          num: '06',
          labelKey: t('settings.sectionPassword'),
        },
        {
          id: 'account',
          num: '07',
          labelKey: t('settings.sectionAccount'),
        },
      ]
    : [
        { id: 'profile', num: '01', labelKey: t('settings.sectionProfile') },
        {
          id: 'password',
          num: '02',
          labelKey: t('settings.sectionPassword'),
        },
        {
          id: 'account',
          num: '03',
          labelKey: t('settings.sectionAccount'),
        },
      ];

  return (
    <div
      className="min-h-screen"
      style={{ background: 'var(--paper)' }}
    >
      {/* ── Editorial hero ─────────────────────────────────────────── */}
      <section
        className="max-w-6xl mx-auto px-6 md:px-8"
        style={{
          paddingTop: 48,
          paddingBottom: 56,
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <Kicker>
          {isCraftsman
            ? t('settings.kickerCraftsman')
            : t('settings.kickerCustomer')}
        </Kicker>

        <div
          className="grid items-end gap-10 lg:gap-16 mt-5 grid-cols-1 lg:grid-cols-[1fr_min(360px,35%)]"
        >
          <div>
            <h1
              className="serif"
              style={{
                fontSize: 'clamp(40px, 6vw, 96px)',
                lineHeight: 0.95,
                margin: 0,
                letterSpacing: '-0.035em',
                fontWeight: 400,
                color: 'var(--ink)',
              }}
            >
              {t('settings.heroTitle')}{' '}
              <em style={{ color: 'var(--accent)' }}>
                {t('settings.heroTitleEm')}
              </em>
            </h1>
            <p
              style={{
                fontSize: 16,
                marginTop: 24,
                maxWidth: 520,
                opacity: 0.72,
                lineHeight: 1.55,
              }}
            >
              {isCraftsman
                ? t('settings.heroSubCraftsman')
                : t('settings.heroSubCustomer')}
            </p>
          </div>

          <CompletenessCard
            pct={completeness}
            label={t('settings.completeness')}
            hint={t('settings.completenessHint')}
          />
        </div>
      </section>

      {/* ── Sidebar + form sections ────────────────────────────────── */}
      <section
        className="max-w-6xl mx-auto px-6 md:px-8"
        style={{ paddingTop: 64, paddingBottom: 140 }}
      >
        <div
          className="grid items-start gap-10 lg:gap-[72px] grid-cols-1 lg:grid-cols-[220px_1fr]"
        >
          <SidebarNav
            sections={sections}
            activeSection={activeSection}
            onNavigate={setActiveSection}
            indexLabel={t('settings.sidebarIndex')}
          />

          {/* Form sections */}
          <div className="flex flex-col min-w-0" style={{ gap: 72 }}>
            {/* Profile */}
            <FormBlock
              id="profile"
              num="01"
              title={t('settings.sectionProfile')}
            >
              <ProfileSection
                user={user}
                onPhotoUpdated={updateProfilePhoto}
                onUserUpdated={updateUser}
                craftsmanHydration={hydration}
                portfolioUrls={portfolioUrls}
              />
            </FormBlock>

            {/* Portfolio (craftsman) */}
            {isCraftsman && (
              <FormBlock
                id="portfolio"
                num="02"
                title={t('settings.sectionPortfolio')}
              >
                <PortfolioSection
                  urls={portfolioUrls}
                  onChange={setPortfolioUrls}
                />
              </FormBlock>
            )}

            {/* Verification (craftsman) */}
            {isCraftsman && (
              <FormBlock
                id="verification"
                num="03"
                title={t('settings.sectionVerification')}
              >
                <VerificationSection
                  status={verificationStatus}
                  deniedReason={verificationDeniedReason}
                  onStatusChange={setVerificationStatus}
                />
              </FormBlock>
            )}

            {/* Schedule (craftsman) */}
            {isCraftsman && (
              <FormBlock
                id="schedule"
                num="04"
                title={t('settings.sectionSchedule')}
              >
                <ScheduleSection
                  scheduleJson={hydration?.availabilitySchedule}
                />
              </FormBlock>
            )}

            {/* Map visibility (craftsman) */}
            {isCraftsman && (
              <FormBlock
                id="map"
                num="05"
                title={t('settings.sectionMap')}
              >
                <ServiceLocationSection />
              </FormBlock>
            )}

            {/* Password */}
            <FormBlock
              id="password"
              num={isCraftsman ? '06' : '02'}
              title={t('settings.sectionPassword')}
            >
              <PasswordSection />
            </FormBlock>

            {/* Account */}
            <FormBlock
              id="account"
              num={isCraftsman ? '07' : '03'}
              title={t('settings.sectionAccount')}
            >
              <AccountInfoSection user={user} />
            </FormBlock>
          </div>
        </div>
      </section>
    </div>
  );
}
