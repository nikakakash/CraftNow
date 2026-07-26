'use client';

import { useLanguage } from '@/lib/i18n';
import { COMPANY } from '@/lib/company';

export default function TermsPageClient() {
  const { t, locale } = useLanguage();

  const legalName = locale === 'ka' ? COMPANY.legalNameKa : COMPANY.legalNameEn;
  const city = locale === 'ka' ? COMPANY.cityKa : COMPANY.cityEn;

  const SECTIONS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10].map((i) => ({
    titleKey: `terms.section${i}Title`,
    contentKey: `terms.section${i}Content`,
  }));

  const merchantRows = [
    { label: t('terms.merchantNameLabel'), value: legalName },
    { label: t('terms.idCodeLabel'), value: COMPANY.idCode },
    { label: t('terms.cityLabel'), value: city },
    { label: t('terms.emailLabel'), value: COMPANY.email },
    { label: t('terms.phoneLabel'), value: COMPANY.phone },
  ];

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-4xl mx-auto">
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl text-stone-900 dark:text-stone-100 font-extrabold mb-4">
            {t('terms.title')}
          </h1>
          <p className="text-stone-400 dark:text-stone-500 text-sm">
            {t('terms.lastUpdated')} · {t('terms.version')}
          </p>
        </section>

        {/* Merchant details */}
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6 mb-6">
          <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-4">
            {t('terms.merchantTitle')}
          </h2>
          <dl className="space-y-2.5">
            {merchantRows.map((row) => (
              <div key={row.label} className="flex justify-between gap-4 text-sm">
                <dt className="text-stone-500 dark:text-stone-400">{row.label}</dt>
                <dd className="text-stone-900 dark:text-stone-100 font-medium text-right">{row.value}</dd>
              </div>
            ))}
          </dl>
        </div>

        <div className="space-y-6">
          {SECTIONS.map((section, idx) => (
            <div key={idx} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
              <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-3">
                {`${idx + 1}. ${t(section.titleKey)}`}
              </h2>
              <p className="text-stone-700 dark:text-stone-300 text-sm leading-relaxed">
                {t(section.contentKey)}
              </p>
            </div>
          ))}
        </div>
      </div>
    </main>
  );
}
