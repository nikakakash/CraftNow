'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useLanguage } from '@/lib/i18n';
import { useAuth } from '@/lib/auth-context';
import { api } from '@/lib/api';
import { formatGEL } from '@/lib/utils';
import { CreditPackType } from '@/lib/types';
import type { CreditPackInfoDto } from '@/lib/types';
import { Kicker } from '@/components/editorial/Kicker';
import { PaymentMarks } from '@/components/editorial/PaymentMarks';

// Fallback mirrors appsettings Credits:Packs — used only if the public
// /credits/packs endpoint is unreachable, so the page always shows prices.
const FALLBACK_PACKS: CreditPackInfoDto[] = [
  { pack: CreditPackType.Starter, name: 'Starter', priceGel: 20, credits: 15, perCredit: 1.33 },
  { pack: CreditPackType.Standard, name: 'Standard', priceGel: 55, credits: 45, perCredit: 1.22 },
  { pack: CreditPackType.Pro, name: 'Pro', priceGel: 110, credits: 100, perCredit: 1.1 },
];

export default function PricingPageClient() {
  const { t } = useLanguage();
  const { user } = useAuth();
  const [packs, setPacks] = useState<CreditPackInfoDto[]>(FALLBACK_PACKS);

  // Coins live on the craftsman dashboard's credits tab. Logged-out visitors go
  // through login first — with the credits tab preserved in `redirect` so they
  // land on it afterwards, and so login can show the "sign in to buy coins" copy.
  const creditsTarget = '/dashboard?tab=credits';
  const ctaHref = user
    ? creditsTarget
    : `/auth/login?redirect=${encodeURIComponent(creditsTarget)}`;

  useEffect(() => {
    api.credits
      .packs()
      .then((res) => {
        if (res.length > 0) setPacks(res);
      })
      .catch(() => {
        /* keep fallback */
      });
  }, []);

  const packName = (pack: CreditPackType) => {
    switch (pack) {
      case CreditPackType.Starter:
        return t('credits.packStarter');
      case CreditPackType.Standard:
        return t('credits.packStandard');
      case CreditPackType.Pro:
        return t('credits.packPro');
      default:
        return '';
    }
  };

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-5xl mx-auto">
        {/* Header */}
        <section className="text-center mb-10">
          <Kicker className="justify-center mb-4">{t('pricing.kicker')}</Kicker>
          <h1 className="serif text-4xl md:text-5xl text-stone-900 dark:text-stone-100 mb-4" style={{ letterSpacing: '-0.02em' }}>
            {t('pricing.title')}
          </h1>
          <p className="text-stone-600 dark:text-stone-400 text-base max-w-2xl mx-auto leading-relaxed">
            {t('pricing.intro')}
          </p>
        </section>

        {/* Packs */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-5 mb-8">
          {packs.map((pack) => (
            <div
              key={pack.pack}
              className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-6 flex flex-col items-center text-center"
            >
              <span className="font-mono text-[11px] uppercase tracking-[0.12em] opacity-55 mb-3">
                {packName(pack.pack)}
              </span>
              <span className="serif text-5xl text-stone-900 dark:text-stone-100 leading-none mb-1">
                {pack.credits}
              </span>
              <span className="text-sm text-stone-500 dark:text-stone-400 mb-4">
                {t('pricing.coinsUnit')}
              </span>
              <span className="text-2xl font-semibold text-stone-900 dark:text-stone-100">
                {formatGEL(pack.priceGel)}
              </span>
              <span className="text-xs text-stone-500 dark:text-stone-400 mt-1">
                {formatGEL(pack.perCredit)} / {t('credits.perCredit')}
              </span>
            </div>
          ))}
        </div>

        {/* CTA */}
        <div className="text-center mb-14">
          <Link
            href={ctaHref}
            className="inline-flex items-center justify-center rounded-xl px-8 py-3.5 text-[15px] font-medium transition-colors"
            style={{ background: 'var(--ink)', color: 'var(--paper)' }}
          >
            {t('pricing.cta')}
          </Link>
          <p className="text-xs text-stone-400 dark:text-stone-500 mt-3">{t('pricing.ctaNote')}</p>
        </div>

        {/* How coins work + refund note */}
        <div className="grid grid-cols-1 md:grid-cols-2 gap-5 mb-10">
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-6">
            <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-2">
              {t('pricing.howTitle')}
            </h2>
            <p className="text-sm text-stone-600 dark:text-stone-300 leading-relaxed">
              {t('pricing.how')}
            </p>
          </div>
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] p-6">
            <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-2">
              {t('pricing.refundTitle')}
            </h2>
            <p className="text-sm text-stone-600 dark:text-stone-300 leading-relaxed">
              {t('pricing.nonRefundable')}
            </p>
          </div>
        </div>

        {/* Accepted payments */}
        <div className="flex flex-col items-center gap-3">
          <span className="font-mono text-[11px] uppercase tracking-[0.12em] opacity-55">
            {t('pricing.accepted')}
          </span>
          <PaymentMarks />
        </div>
      </div>
    </main>
  );
}
