'use client';

import { useLanguage } from '@/lib/i18n';
import { COMPANY } from '@/lib/company';

export default function PrivacyPageClient() {
  const { t, locale } = useLanguage();

  const legalName = locale === 'ka' ? COMPANY.legalNameKa : COMPANY.legalNameEn;
  const city = locale === 'ka' ? COMPANY.cityKa : COMPANY.cityEn;

  // Section count is driven by the dict — add a `sectionNTitle`/`sectionNContent`
  // pair in all three dicts to extend the policy.
  const SECTIONS = Array.from({ length: 10 }, (_, i) => ({
    titleKey: `privacy.section${i + 1}Title`,
    contentKey: `privacy.section${i + 1}Content`,
  }));

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-4xl mx-auto">
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl text-stone-900 dark:text-stone-100 font-extrabold mb-4">
            {t('privacy.title')}
          </h1>
          <p className="text-stone-500 dark:text-stone-400 text-sm">
            {t('privacy.lastUpdated')} · {t('privacy.version')}
          </p>
        </section>

        {/* Data controller */}
        <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6 mb-6">
          <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-3">
            {t('terms.merchantTitle')}
          </h2>
          <p className="text-stone-900 dark:text-stone-100 font-medium">{legalName}</p>
          <p className="text-stone-500 dark:text-stone-400 text-sm mt-0.5">
            {t('terms.idCodeLabel')}: {COMPANY.idCode}
          </p>
          <p className="text-stone-500 dark:text-stone-400 text-sm mt-0.5">{city}</p>
          <p className="text-stone-500 dark:text-stone-400 text-sm mt-0.5">
            <a href={`mailto:${COMPANY.email}`} className="hover:underline">{COMPANY.email}</a>
            {' · '}
            <a href={`tel:${COMPANY.phoneHref}`} className="hover:underline">{COMPANY.phone}</a>
          </p>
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
