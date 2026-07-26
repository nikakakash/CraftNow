'use client';

import { Suspense, useEffect, useMemo, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { UserRole } from '@/lib/types';
import { Kicker } from '@/components/editorial/Kicker';
import { CustomerJobsTab } from '@/components/dashboard/CustomerJobsTab';
import { CustomerBookingsTab } from '@/components/dashboard/CustomerBookingsTab';
import { CraftsmanBidsTab } from '@/components/dashboard/CraftsmanBidsTab';
import { CraftsmanOrdersTab } from '@/components/dashboard/CraftsmanOrdersTab';
import { CraftsmanStatsSection } from '@/components/dashboard/CraftsmanStatsSection';
import { CraftsmanCreditsTab } from '@/components/dashboard/CraftsmanCreditsTab';
import { Spinner } from '@/components/ui/Spinner';
import { Clock, XCircle } from 'lucide-react';

// ---------------------------------------------------------------------------
// Valid tab keys per role. Used to validate a ?tab= query param before
// trusting it — a bad or mismatched value falls back to the role's default.
// ---------------------------------------------------------------------------
const CUSTOMER_TABS = ['jobs', 'bookings'] as const;
const CRAFTSMAN_TABS = ['bids', 'orders', 'credits'] as const;

// ---------------------------------------------------------------------------
// Editorial Tab Bar
// ---------------------------------------------------------------------------
interface TabDef { key: string; label: string; count?: number }

function EditorialTabs({
  tabs,
  activeTab,
  onTabChange,
}: {
  tabs: TabDef[];
  activeTab: string;
  onTabChange: (key: string) => void;
}) {
  return (
    <div
      className="flex gap-8 relative"
      style={{ borderBottom: '1px solid var(--line-soft)' }}
    >
      {tabs.map((tab) => {
        const active = activeTab === tab.key;
        return (
          <button
            key={tab.key}
            onClick={() => onTabChange(tab.key)}
            className="relative cursor-pointer bg-transparent border-none inline-flex items-center gap-2"
            style={{
              padding: '16px 0',
              fontFamily: 'inherit',
              color: 'var(--ink)',
              fontSize: 18,
              fontWeight: active ? 600 : 400,
              opacity: active ? 1 : 0.55,
              letterSpacing: '-0.01em',
              transition: 'opacity 0.2s',
            }}
          >
            {tab.label}
            {tab.count != null && (
              <span
                className="font-mono"
                style={{
                  fontSize: 10,
                  padding: '2px 6px',
                  borderRadius: 4,
                  background: 'var(--paper-warm)',
                  letterSpacing: '0.06em',
                  opacity: 0.7,
                }}
              >
                {tab.count}
              </span>
            )}
            {active && (
              <span
                className="absolute left-0 right-0"
                style={{
                  bottom: -1,
                  height: 2,
                  background: 'var(--accent)',
                }}
              />
            )}
          </button>
        );
      })}
    </div>
  );
}

// ---------------------------------------------------------------------------
// Quick-action CTA (customer only)
// ---------------------------------------------------------------------------
function QuickActionBanner() {
  const router = useRouter();
  const { t } = useLanguage();
  const [hover, setHover] = useState(false);

  return (
    <div
      onClick={() => router.push('/jobs/new')}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      className="cursor-pointer"
      style={{
        padding: 'clamp(20px, 4vw, 28px) clamp(16px, 4vw, 36px)',
        borderRadius: 16,
        background: hover ? 'var(--ink)' : 'var(--ink)',
        color: 'var(--paper)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'space-between',
        transition: 'opacity 0.25s',
        opacity: hover ? 0.92 : 1,
        marginBottom: 36,
      }}
    >
      <div>
        <div
          className="font-mono uppercase"
          style={{
            fontSize: 11,
            letterSpacing: '0.12em',
            opacity: 0.6,
            marginBottom: 10,
            color: 'var(--paper)',
          }}
        >
          {t('dashboard.quickActionKicker')}
        </div>
        <div
          className="serif"
          style={{
            fontSize: 'clamp(24px, 3vw, 36px)',
            lineHeight: 1,
            letterSpacing: '-0.025em',
          }}
        >
          {t('dashboard.quickActionTitle')}{' '}
          <em style={{ color: 'var(--accent)' }}>
            {t('dashboard.quickActionTitleEm')} &rarr;
          </em>
        </div>
      </div>
      <div style={{ fontSize: 13, opacity: 0.7, whiteSpace: 'nowrap' }}>
        {t('dashboard.quickActionSub')}
      </div>
    </div>
  );
}

// ---------------------------------------------------------------------------
// Verification banner for unverified craftsmen
// ---------------------------------------------------------------------------
function VerificationBanner({ status, t }: { status: string; t: (key: string) => string }) {
  const isPending = status === 'Pending';
  const isDenied = status === 'Denied';

  if (!isPending && !isDenied) return null;

  const Icon = isPending ? Clock : XCircle;
  const bg = isPending ? 'rgba(245, 158, 11, 0.08)' : 'rgba(239, 68, 68, 0.08)';
  const borderColor = isPending ? 'rgba(245, 158, 11, 0.3)' : 'rgba(239, 68, 68, 0.3)';
  const iconColor = isPending ? 'var(--accent)' : '#ef4444';

  return (
    <section className="max-w-6xl mx-auto px-6 md:px-8 pt-8">
      <div
        style={{
          padding: 'clamp(20px, 3vw, 28px) clamp(16px, 3vw, 32px)',
          borderRadius: 12,
          border: `1.5px solid ${borderColor}`,
          background: bg,
          display: 'flex',
          alignItems: 'flex-start',
          gap: 16,
        }}
      >
        <Icon size={24} style={{ color: iconColor, flexShrink: 0, marginTop: 2 }} />
        <div>
          <h3
            className="serif"
            style={{
              fontSize: 'clamp(18px, 2.5vw, 24px)',
              letterSpacing: '-0.01em',
              margin: 0,
              marginBottom: 6,
              color: 'var(--ink)',
            }}
          >
            {isPending ? t('verification.pendingTitle') : t('verification.deniedTitle')}
          </h3>
          <p style={{ color: 'var(--muted)', margin: 0, lineHeight: 1.6, fontSize: 14 }}>
            {isPending ? t('verification.pendingBody') : t('verification.deniedBody')}
          </p>
        </div>
      </div>
    </section>
  );
}

// ---------------------------------------------------------------------------
// Main dashboard content
// ---------------------------------------------------------------------------
function DashboardContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { user, isLoading: authLoading } = useAuth();
  const { t, locale } = useLanguage();
  const [activeTab, setActiveTab] = useState('');

  // Propagated to tab components so they can scroll + visually highlight the
  // specific row that matches — used by the bid notifications.
  const highlightId = searchParams.get('highlight') ?? null;

  useEffect(() => {
    if (!authLoading && !user) {
      // Preserve the requested tab (and any other query) so that, after login,
      // the user lands exactly where they were headed — e.g. the pricing page's
      // "buy coins" CTA points here with ?tab=credits.
      const qs = searchParams.toString();
      const target = `/dashboard${qs ? `?${qs}` : ''}`;
      router.push(`/auth/login?redirect=${encodeURIComponent(target)}`);
    }
  }, [user, authLoading, router, searchParams]);

  useEffect(() => {
    if (!user || activeTab) return;
    const requested = searchParams.get('tab');
    const validTabs =
      user.role === UserRole.Customer ? CUSTOMER_TABS : CRAFTSMAN_TABS;
    const matched = validTabs.find((k) => k === requested);
    setActiveTab(
      matched ??
        (user.role === UserRole.Customer ? 'jobs' : 'bids'),
    );
  }, [user, activeTab, searchParams]);

  // Formatted date for the header
  const dateStr = useMemo(() => {
    const loc = locale === 'ka' ? 'ka-GE' : 'en-US';
    return new Date().toLocaleDateString(loc, {
      weekday: 'long',
      month: 'long',
      day: 'numeric',
    });
  }, [locale]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }
  if (!user) return null;

  const isCustomer = user.role === UserRole.Customer;
  const isCraftsman = !isCustomer;
  const isVerified = user.verificationStatus === 'Approved' || !isCraftsman;
  const verificationStatus = user.verificationStatus ?? 'None';

  const tabs: TabDef[] = isCustomer
    ? [
        { key: 'jobs', label: t('dashboard.customerJobs') },
        { key: 'bookings', label: t('dashboard.customerBookings') },
      ]
    : [
        { key: 'bids', label: t('dashboard.craftsmanBids') },
        { key: 'orders', label: t('dashboard.craftsmanOrders') },
        { key: 'credits', label: t('credits.balance') },
      ];

  return (
    <div
      className="min-h-screen"
      style={{ paddingTop: 0, background: 'var(--paper)' }}
    >
      {/* ── Editorial hero header ────────────────────────────────── */}
      <section
        className="max-w-6xl mx-auto px-6 md:px-8"
        style={{
          paddingTop: 48,
          paddingBottom: 40,
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <div className="flex items-center justify-between mb-5">
          <Kicker>
            {isCustomer
              ? t('dashboard.kickerCustomer')
              : t('dashboard.kickerCraftsman')}
          </Kicker>
          <span
            className="font-mono"
            style={{
              fontSize: 11,
              letterSpacing: '0.08em',
              opacity: 0.55,
            }}
          >
            {dateStr}
          </span>
        </div>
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
          {t('dashboard.welcomeTitle')}{' '}
          <em style={{ color: 'var(--accent)' }}>
            {user.fullName}!
          </em>
        </h1>
      </section>

      {/* ── Verification banner (unverified craftsmen) ────────────── */}
      {isCraftsman && !isVerified && (
        <VerificationBanner status={verificationStatus} t={t} />
      )}

      {/* ── Stats (craftsman only, verified) ──────────────────────── */}
      {isCraftsman && isVerified && (
        <section className="max-w-6xl mx-auto px-6 md:px-8 pt-8 pb-4">
          <CraftsmanStatsSection />
        </section>
      )}

      {/* ── Quick-action banner (customer only) ──────────────────── */}
      {isCustomer && (
        <section className="max-w-6xl mx-auto px-6 md:px-8 pt-8">
          <QuickActionBanner />
        </section>
      )}

      {/* ── Tabs + content ───────────────────────────────────────── */}
      <section className="max-w-6xl mx-auto px-6 md:px-8 pb-32">
        <div className="mb-8">
          <EditorialTabs
            tabs={tabs}
            activeTab={activeTab}
            onTabChange={setActiveTab}
          />
        </div>

        {isCustomer ? (
          <>
            {activeTab === 'jobs' && (
              <CustomerJobsTab highlightId={highlightId} />
            )}
            {activeTab === 'bookings' && (
              <CustomerBookingsTab highlightId={highlightId} />
            )}
          </>
        ) : (
          <>
            {activeTab === 'bids' && (
              <CraftsmanBidsTab highlightId={highlightId} />
            )}
            {activeTab === 'orders' && (
              <CraftsmanOrdersTab highlightId={highlightId} />
            )}
            {activeTab === 'credits' && <CraftsmanCreditsTab />}
          </>
        )}
      </section>
    </div>
  );
}

/**
 * Dashboard's `?tab=` + `?highlight=` query params require `useSearchParams`,
 * which must live inside a `<Suspense>` boundary per Next.js App Router rules.
 */
export default function DashboardPage() {
  return (
    <Suspense fallback={<div className="min-h-screen" />}>
      <DashboardContent />
    </Suspense>
  );
}
