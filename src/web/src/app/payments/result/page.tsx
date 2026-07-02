'use client';

import { Suspense, useEffect, useState } from 'react';
import { useSearchParams, useRouter } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';
import { useAuth } from '@/lib/auth-context';
import { api } from '@/lib/api';
import { PaymentStatus } from '@/lib/types';
import type { PaymentDto } from '@/lib/types';
import { Kicker } from '@/components/editorial/Kicker';
import { Spinner } from '@/components/ui/Spinner';
import { CheckCircle, XCircle, Clock, ArrowRight } from 'lucide-react';

// ---------------------------------------------------------------------------
// Status icon + message mapping
// ---------------------------------------------------------------------------
function StatusDisplay({
  status,
  t,
}: {
  status: 'loading' | 'success' | 'failed' | 'pending' | 'not-found';
  t: (key: string) => string;
}) {
  const configs = {
    loading: {
      icon: null,
      title: t('payments.result.checking'),
      sub: t('payments.result.checkingSub'),
      color: 'var(--muted)',
    },
    success: {
      icon: CheckCircle,
      title: t('payments.result.successTitle'),
      sub: t('payments.result.successSub'),
      color: '#2FB673',
    },
    failed: {
      icon: XCircle,
      title: t('payments.result.failedTitle'),
      sub: t('payments.result.failedSub'),
      color: '#E53E3E',
    },
    pending: {
      icon: Clock,
      title: t('payments.result.pendingTitle'),
      sub: t('payments.result.pendingSub'),
      color: 'var(--accent)',
    },
    'not-found': {
      icon: XCircle,
      title: t('payments.result.notFoundTitle'),
      sub: t('payments.result.notFoundSub'),
      color: 'var(--muted)',
    },
  };

  const cfg = configs[status];
  const Icon = cfg.icon;

  return (
    <div className="flex flex-col items-center text-center" style={{ gap: 24 }}>
      {status === 'loading' ? (
        <Spinner size="lg" />
      ) : Icon ? (
        <div
          className="inline-flex items-center justify-center"
          style={{
            width: 80,
            height: 80,
            borderRadius: '50%',
            background: `${cfg.color}18`,
          }}
        >
          <Icon style={{ width: 40, height: 40, color: cfg.color }} />
        </div>
      ) : null}
      <h1
        className="serif"
        style={{
          fontSize: 'clamp(28px, 4vw, 48px)',
          lineHeight: 1,
          margin: 0,
          letterSpacing: '-0.025em',
          fontWeight: 400,
          color: 'var(--ink)',
        }}
      >
        {cfg.title}
      </h1>
      <p
        style={{
          fontSize: 16,
          maxWidth: 480,
          opacity: 0.65,
          lineHeight: 1.55,
          margin: 0,
        }}
      >
        {cfg.sub}
      </p>
    </div>
  );
}

// ---------------------------------------------------------------------------
// Main content (needs useSearchParams → Suspense boundary)
// ---------------------------------------------------------------------------
function PaymentResultContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { t } = useLanguage();
  const { user, isLoading: authLoading } = useAuth();
  const [status, setStatus] = useState<
    'loading' | 'success' | 'failed' | 'pending' | 'not-found'
  >('loading');
  const [payment, setPayment] = useState<PaymentDto | null>(null);

  // BOG redirects to this page after payment (success or failure).
  // We use shop_order_id (our bookingId) to look up the payment status.
  const shopOrderId = searchParams.get('shop_order_id');
  const bogOrderId = searchParams.get('order_id');
  // Flitt coin-pack purchases return with ?purchase=<creditPurchaseId>.
  const purchaseId = searchParams.get('purchase');

  useEffect(() => {
    if (authLoading) return;

    // If there's no id of any kind from the redirect, we can't look anything up
    if (!shopOrderId && !bogOrderId && !purchaseId) {
      setStatus('not-found');
      return;
    }

    if (!user) {
      // Not logged in — redirect to login and come back
      router.push(
        `/auth/login?redirect=${encodeURIComponent(`/payments/result?${searchParams.toString()}`)}`,
      );
      return;
    }

    // Coin-pack purchase (Flitt): reconcile against the gateway, which credits coins if paid.
    if (purchaseId) {
      api.credits
        .reconcile(purchaseId)
        .then((res) => {
          if (res.status === 'paid') {
            window.dispatchEvent(new Event('credits-updated'));
            setStatus('success');
          } else if (res.status === 'failed') {
            setStatus('failed');
          } else {
            setStatus('pending');
          }
        })
        .catch(() => setStatus('not-found'));
      return;
    }

    // Look up payment by booking ID
    if (shopOrderId) {
      api.payments
        .listForBooking(shopOrderId)
        .then((payments) => {
          if (payments.length === 0) {
            setStatus('not-found');
            return;
          }
          // Get the most recent payment
          const latest = payments[0];
          setPayment(latest);

          switch (latest.status) {
            case PaymentStatus.Paid:
              setStatus('success');
              break;
            case PaymentStatus.Failed:
            case PaymentStatus.Cancelled:
              setStatus('failed');
              break;
            case PaymentStatus.Pending:
              setStatus('pending');
              break;
            default:
              setStatus('pending');
          }
        })
        .catch(() => {
          setStatus('not-found');
        });
    } else {
      // No shop_order_id — just show a generic pending state
      // The webhook will update the payment status asynchronously
      setStatus('pending');
    }
  }, [user, authLoading, shopOrderId, bogOrderId, purchaseId, router, searchParams]);

  const [hover, setHover] = useState(false);

  return (
    <div
      className="min-h-screen flex flex-col items-center justify-center"
      style={{ background: 'var(--paper)', padding: '48px 24px' }}
    >
      <div
        style={{
          maxWidth: 560,
          width: '100%',
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          gap: 40,
        }}
      >
        <Kicker>{t('payments.result.kicker')}</Kicker>

        <StatusDisplay status={status} t={t} />

        {/* Payment details card */}
        {payment && status !== 'loading' && (
          <div
            style={{
              width: '100%',
              border: '1px solid var(--line-soft)',
              borderRadius: 14,
              padding: 24,
              background: 'var(--paper-warm)',
            }}
          >
            <div
              className="font-mono uppercase"
              style={{
                fontSize: 10,
                letterSpacing: '0.1em',
                opacity: 0.5,
                marginBottom: 16,
              }}
            >
              {t('payments.result.details')}
            </div>
            <div className="flex flex-col" style={{ gap: 12 }}>
              <div className="flex justify-between">
                <span style={{ opacity: 0.6, fontSize: 14 }}>
                  {t('payments.result.amount')}
                </span>
                <span style={{ fontWeight: 600, fontSize: 14 }}>
                  {payment.amount} {payment.currency}
                </span>
              </div>
              <div className="flex justify-between">
                <span style={{ opacity: 0.6, fontSize: 14 }}>
                  {t('payments.result.provider')}
                </span>
                <span style={{ fontSize: 14 }}>{payment.provider}</span>
              </div>
              {payment.externalId && (
                <div className="flex justify-between">
                  <span style={{ opacity: 0.6, fontSize: 14 }}>
                    {t('payments.result.transactionId')}
                  </span>
                  <span
                    className="font-mono"
                    style={{ fontSize: 12, opacity: 0.7 }}
                  >
                    {payment.externalId}
                  </span>
                </div>
              )}
            </div>
          </div>
        )}

        {/* Action button */}
        {status !== 'loading' && (
          <button
            onClick={() => router.push('/dashboard')}
            onMouseEnter={() => setHover(true)}
            onMouseLeave={() => setHover(false)}
            className="cursor-pointer border-none inline-flex items-center gap-3"
            style={{
              padding: '16px 32px',
              borderRadius: 12,
              background: hover ? 'var(--accent)' : 'var(--ink)',
              color: 'var(--paper)',
              fontSize: 15,
              fontWeight: 500,
              fontFamily: 'inherit',
              transition: 'background 0.25s',
            }}
          >
            {t('payments.result.goToDashboard')}
            <ArrowRight style={{ width: 16, height: 16 }} />
          </button>
        )}
      </div>
    </div>
  );
}

// ---------------------------------------------------------------------------
// Page wrapper with Suspense (useSearchParams requirement)
// ---------------------------------------------------------------------------
export default function PaymentResultPage() {
  return (
    <Suspense
      fallback={
        <div className="min-h-screen flex items-center justify-center">
          <Spinner size="lg" />
        </div>
      }
    >
      <PaymentResultContent />
    </Suspense>
  );
}
