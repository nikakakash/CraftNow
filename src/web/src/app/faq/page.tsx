'use client';

import { useState } from 'react';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';

function ChevronIcon({ open }: { open: boolean }) {
  return (
    <svg
      xmlns="http://www.w3.org/2000/svg"
      className={`h-5 w-5 text-amber-400 transition-transform duration-300 ${open ? 'rotate-180' : ''}`}
      fill="none"
      viewBox="0 0 24 24"
      stroke="currentColor"
    >
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 9l-7 7-7-7" />
    </svg>
  );
}

export default function FAQPage() {
  const [openItems, setOpenItems] = useState<Record<string, boolean>>({});
  const { t } = useLanguage();

  const FAQ_SECTIONS = [
    {
      title: t('faq.forCustomers'),
      items: [
        { q: t('faq.q1'), a: t('faq.a1') },
        { q: t('faq.q2'), a: t('faq.a2') },
        { q: t('faq.q3'), a: t('faq.a3') },
        { q: t('faq.q4'), a: t('faq.a4') },
      ],
    },
    {
      title: t('faq.forCraftsmen'),
      items: [
        { q: t('faq.q5'), a: t('faq.a5') },
        { q: t('faq.q6'), a: t('faq.a6') },
        { q: t('faq.q7'), a: t('faq.a7') },
      ],
    },
    {
      title: t('faq.general'),
      items: [
        { q: t('faq.q8'), a: t('faq.a8') },
        { q: t('faq.q9'), a: t('faq.a9') },
      ],
    },
  ];

  const toggle = (key: string) => {
    setOpenItems((prev) => ({ ...prev, [key]: !prev[key] }));
  };

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-3xl mx-auto">
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl font-extrabold gradient-text mb-4">
            {t('faq.title')}
          </h1>
          <p className="text-slate-400 text-lg">
            {t('faq.subtitle')}
          </p>
        </section>

        <div className="space-y-10">
          {FAQ_SECTIONS.map((section) => (
            <section key={section.title}>
              <h2 className="text-xl font-bold text-white mb-4">{section.title}</h2>
              <GlassCard className="p-0 overflow-hidden">
                <div className="divide-y divide-white/5">
                  {section.items.map((item, idx) => {
                    const key = `${section.title}-${idx}`;
                    const isOpen = !!openItems[key];
                    return (
                      <div key={key}>
                        <button
                          onClick={() => toggle(key)}
                          className={`w-full flex items-center justify-between px-6 py-4 text-left transition-colors duration-200 ${
                            isOpen
                              ? 'text-amber-400'
                              : 'text-slate-200 hover:text-white'
                          }`}
                        >
                          <span className="font-medium pr-4">{item.q}</span>
                          <ChevronIcon open={isOpen} />
                        </button>
                        <div
                          className={`overflow-hidden transition-all duration-300 ${
                            isOpen ? 'max-h-40 opacity-100' : 'max-h-0 opacity-0'
                          }`}
                        >
                          <p className="px-6 pb-4 text-slate-400 text-sm leading-relaxed">
                            {item.a}
                          </p>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </GlassCard>
            </section>
          ))}
        </div>
      </div>
    </main>
  );
}
