'use client';

import { useState } from 'react';
import { GlassCard } from '@/components/ui/GlassCard';

interface FAQItem {
  q: string;
  a: string;
}

interface FAQSection {
  title: string;
  items: FAQItem[];
}

const FAQ_SECTIONS: FAQSection[] = [
  {
    title: '\u10DB\u10DD\u10DB\u10EE\u10DB\u10D0\u10E0\u10D4\u10D1\u10DA\u10D4\u10D1\u10D8\u10E1\u10D7\u10D5\u10D8\u10E1',
    items: [
      {
        q: '\u10E0\u10DD\u10D2\u10DD\u10E0 \u10D3\u10D0\u10D5\u10EF\u10D0\u10D5\u10E8\u10DC\u10DD \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8?',
        a: '\u10D0\u10D8\u10E0\u10E9\u10D8\u10D4\u10D7 \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10D9\u10D0\u10E2\u10D0\u10DA\u10DD\u10D2\u10D8\u10D3\u10D0\u10DC, \u10D3\u10D0\u10D0\u10ED\u10D8\u10E0\u10D4\u10D7 \u201C\u10D3\u10D0\u10EF\u10D0\u10D5\u10E8\u10DC\u10D4\u201D \u10E6\u10D8\u10DA\u10D0\u10D9\u10E1, \u10E8\u10D4\u10D0\u10D5\u10E1\u10D4\u10D7 \u10E4\u10DD\u10E0\u10DB\u10D0 \u10D3\u10D0 \u10D2\u10D0\u10D2\u10D6\u10D0\u10D5\u10DC\u10D4\u10D7. \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10DB\u10D8\u10D8\u10E6\u10D4\u10D1\u10E1 \u10D7\u10E5\u10D5\u10D4\u10DC\u10E1 \u10DB\u10DD\u10D7\u10EE\u10DD\u10D5\u10DC\u10D0\u10E1.',
      },
      {
        q: '\u10E0\u10D0\u10DB\u10D3\u10D4\u10DC\u10D8 \u10E6\u10D8\u10E0\u10E1 \u10E1\u10D4\u10E0\u10D5\u10D8\u10E1\u10D8?',
        a: 'CraftNow-\u10E1 \u10D2\u10D0\u10DB\u10DD\u10E7\u10D4\u10DC\u10D4\u10D1\u10D0 \u10DB\u10DD\u10DB\u10EE\u10DB\u10D0\u10E0\u10D4\u10D1\u10DA\u10D4\u10D1\u10D8\u10E1\u10D7\u10D5\u10D8\u10E1 \u10E3\u10E4\u10D0\u10E1\u10DD\u10D0. \u10E4\u10D0\u10E1\u10D6\u10D4 \u10DE\u10D8\u10E0\u10D3\u10D0\u10DE\u10D8\u10E0 \u10E8\u10D4\u10D7\u10D0\u10DC\u10EE\u10DB\u10D3\u10D4\u10D1\u10D8\u10D7 \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D7\u10D0\u10DC.',
      },
      {
        q: '\u10E0\u10DD\u10D2\u10DD\u10E0 \u10D2\u10D0\u10D5\u10D0\u10E3\u10E5\u10DB\u10DD \u10EF\u10D0\u10D5\u10E8\u10D0\u10DC\u10D8?',
        a: '\u10E9\u10D4\u10DB\u10D8 \u10DE\u10D0\u10DC\u10D4\u10DA\u10D8\u10D3\u10D0\u10DC \u10E8\u10D4\u10D2\u10D8\u10EB\u10DA\u10D8\u10D0\u10D7 \u10EF\u10D0\u10D5\u10E8\u10DC\u10D8\u10E1 \u10D2\u10D0\u10E3\u10E5\u10DB\u10D4\u10D1\u10D0 \u10E1\u10D0\u10DC\u10D0\u10DB \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10D0\u10E0 \u10DB\u10D8\u10D8\u10E6\u10D4\u10D1\u10E1 \u10DB\u10D0\u10E1.',
      },
      {
        q: '\u10E8\u10D4\u10DB\u10D8\u10EB\u10DA\u10D8\u10D0 \u10E0\u10D0\u10DB\u10D3\u10D4\u10DC\u10D8\u10DB\u10D4 \u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D8\u10E1\u10D2\u10D0\u10DC \u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D8\u10E1 \u10DB\u10D8\u10E6\u10D4\u10D1\u10D0?',
        a: '\u10D3\u10D8\u10D0\u10EE! \u10D2\u10D0\u10DC\u10D0\u10D7\u10D0\u10D5\u10E1\u10D4\u10D7 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD \u10D3\u10D0 \u10DB\u10D8\u10D8\u10E6\u10D4\u10D7 \u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D4\u10D1\u10D8 \u10E1\u10EE\u10D5\u10D0\u10D3\u10D0\u10E1\u10EE\u10D5\u10D0 \u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D8\u10E1\u10D2\u10D0\u10DC.',
      },
    ],
  },
  {
    title: '\u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D4\u10D1\u10D8\u10E1\u10D7\u10D5\u10D8\u10E1',
    items: [
      {
        q: '\u10E0\u10DD\u10D2\u10DD\u10E0 \u10D3\u10D0\u10D5\u10E0\u10D4\u10D2\u10D8\u10E1\u10E2\u10E0\u10D8\u10E0\u10D3\u10D4 \u10E0\u10DD\u10D2\u10DD\u10E0\u10EA \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8?',
        a: '\u10E0\u10D4\u10D2\u10D8\u10E1\u10E2\u10E0\u10D0\u10EA\u10D8\u10D8\u10E1 \u10D2\u10D5\u10D4\u10E0\u10D3\u10D6\u10D4 \u10D0\u10D8\u10E0\u10E9\u10D8\u10D4\u10D7 \u201C\u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8\u201D, \u10DB\u10D8\u10E3\u10D7\u10D8\u10D7\u10D4\u10D7 \u10D7\u10E5\u10D5\u10D4\u10DC\u10D8 \u10E1\u10DE\u10D4\u10EA\u10D8\u10D0\u10DA\u10DD\u10D1\u10D0 \u10D3\u10D0 \u10E8\u10D4\u10D0\u10D5\u10E1\u10D4\u10D7 \u10DE\u10E0\u10DD\u10E4\u10D8\u10DA\u10D8.',
      },
      {
        q: '\u10E0\u10D0\u10DB\u10D3\u10D4\u10DC\u10D8 \u10E6\u10D8\u10E0\u10E1 CraftNow-\u10E1 \u10D2\u10D0\u10DB\u10DD\u10E7\u10D4\u10DC\u10D4\u10D1\u10D0?',
        a: '\u10D0\u10DB\u10EF\u10D0\u10DB\u10D0\u10D3 CraftNow \u10E1\u10E0\u10E3\u10DA\u10D8\u10D0\u10D3 \u10E3\u10E4\u10D0\u10E1\u10DD\u10D0 \u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D4\u10D1\u10D8\u10E1\u10D7\u10D5\u10D8\u10E1\u10D0\u10EA.',
      },
      {
        q: '\u10E0\u10DD\u10D2\u10DD\u10E0 \u10DB\u10D8\u10D5\u10D8\u10E6\u10DD \u10DB\u10D4\u10E2\u10D8 \u10E8\u10D4\u10D9\u10D5\u10D4\u10D7\u10D0?',
        a: '\u10E8\u10D4\u10D0\u10D5\u10E1\u10D4\u10D7 \u10DE\u10E0\u10DD\u10E4\u10D8\u10DA\u10D8 \u10E1\u10E0\u10E3\u10DA\u10D0\u10D3, \u10DB\u10D8\u10D8\u10E6\u10D4\u10D7 \u10D9\u10D0\u10E0\u10D2\u10D8 \u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D4\u10D1\u10D8 \u10D3\u10D0 \u10D8\u10E7\u10D0\u10D5\u10D8\u10D7 \u10D0\u10E5\u10E2\u10D8\u10E3\u10E0\u10D8 \u10DE\u10DA\u10D0\u10E2\u10E4\u10DD\u10E0\u10DB\u10D0\u10D6\u10D4.',
      },
    ],
  },
  {
    title: '\u10D6\u10DD\u10D2\u10D0\u10D3\u10D8',
    items: [
      {
        q: '\u10E3\u10E1\u10D0\u10E4\u10E0\u10D7\u10EE\u10DD\u10D0 \u10D7\u10E3 \u10D0\u10E0\u10D0 CraftNow?',
        a: '\u10D3\u10D8\u10D0\u10EE, \u10E7\u10D5\u10D4\u10DA\u10D0 \u10DB\u10DD\u10DB\u10EE\u10DB\u10D0\u10E0\u10D4\u10D1\u10D4\u10DA\u10D8 \u10D3\u10D0 \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10D2\u10D0\u10D3\u10D8\u10E1 \u10E0\u10D4\u10D2\u10D8\u10E1\u10E2\u10E0\u10D0\u10EA\u10D8\u10D0\u10E1. \u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D4\u10D1\u10D8\u10E1 \u10E1\u10D8\u10E1\u10E2\u10D4\u10DB\u10D0 \u10D2\u10D4\u10EE\u10DB\u10D0\u10E0\u10D4\u10D1\u10D0\u10D7 \u10E1\u10D0\u10DC\u10D3\u10DD \u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D8\u10E1 \u10D0\u10E0\u10E9\u10D4\u10D5\u10D0\u10E8\u10D8.',
      },
      {
        q: '\u10E0\u10DD\u10D2\u10DD\u10E0 \u10EE\u10D3\u10D4\u10D1\u10D0 \u10D2\u10D0\u10D3\u10D0\u10EE\u10D3\u10D0?',
        a: '\u10D2\u10D0\u10D3\u10D0\u10EE\u10D3\u10D0 \u10EE\u10D3\u10D4\u10D1\u10D0 \u10DE\u10D8\u10E0\u10D3\u10D0\u10DE\u10D8\u10E0 \u10DB\u10DD\u10DB\u10EE\u10DB\u10D0\u10E0\u10D4\u10D1\u10D4\u10DA\u10E1\u10D0 \u10D3\u10D0 \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10E1 \u10E8\u10DD\u10E0\u10D8\u10E1. CraftNow \u10D0\u10E0 \u10D0\u10DB\u10E3\u10E8\u10D0\u10D5\u10D4\u10D1\u10E1 \u10D2\u10D0\u10D3\u10D0\u10EE\u10D3\u10D4\u10D1\u10E1.',
      },
    ],
  },
];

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

  const toggle = (key: string) => {
    setOpenItems((prev) => ({ ...prev, [key]: !prev[key] }));
  };

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-3xl mx-auto">
        {/* Hero */}
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl font-extrabold gradient-text mb-4">
            {'\u10EE\u10E8\u10D8\u10E0\u10D0\u10D3 \u10D3\u10D0\u10E1\u10DB\u10E3\u10DA\u10D8 \u10D9\u10D8\u10D7\u10EE\u10D5\u10D4\u10D1\u10D8'}
          </h1>
          <p className="text-slate-400 text-lg">
            {'\u10DE\u10D0\u10E1\u10E3\u10EE\u10D4\u10D1\u10D8 \u10EE\u10E8\u10D8\u10E0\u10D0\u10D3 \u10D3\u10D0\u10E1\u10DB\u10E3\u10DA \u10D9\u10D8\u10D7\u10EE\u10D5\u10D4\u10D1\u10D6\u10D4'}
          </p>
        </section>

        {/* FAQ Sections */}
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
