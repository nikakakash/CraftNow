'use client';

import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';

export default function PrivacyPage() {
  const { t } = useLanguage();

  const SECTIONS = [
    { titleKey: 'privacy.section1Title', contentKey: 'privacy.section1Content' },
    { titleKey: 'privacy.section2Title', contentKey: 'privacy.section2Content' },
    { titleKey: 'privacy.section3Title', contentKey: 'privacy.section3Content' },
    { titleKey: 'privacy.section4Title', contentKey: 'privacy.section4Content' },
    { titleKey: 'privacy.section5Title', contentKey: 'privacy.section5Content' },
  ];

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-4xl mx-auto">
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl font-extrabold gradient-text mb-4">
            {t('privacy.title')}
          </h1>
        </section>

        <div className="space-y-6">
          {SECTIONS.map((section, idx) => (
            <GlassCard key={idx} className="p-6">
              <h2 className="text-lg font-semibold text-white mb-3">
                {`${idx + 1}. ${t(section.titleKey)}`}
              </h2>
              <p className="text-slate-300 text-sm leading-relaxed">
                {t(section.contentKey)}
              </p>
            </GlassCard>
          ))}
        </div>
      </div>
    </main>
  );
}
