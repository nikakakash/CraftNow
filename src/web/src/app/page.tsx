'use client';

import Link from 'next/link';
import { Hammer, Search, ArrowRight } from 'lucide-react';
import { useLanguage } from '@/lib/i18n';

/**
 * Minimal role-first entry point. The whole product funnels through one
 * question: are you here to find work, or someone to do the work? Marketing
 * content lives at /discover; this screen stays deliberately uncluttered.
 */
export default function Home() {
  const { t } = useLanguage();

  const cards = [
    {
      // Craftsmen browse open jobs first; login is only required when they act (apply).
      href: '/jobs',
      icon: Hammer,
      kicker: t('cn.choose.craftsman.kicker'),
      title: t('cn.choose.craftsman.title'),
      blurb: t('cn.choose.craftsman.blurb'),
      cta: t('cn.choose.craftsman.cta'),
    },
    {
      href: '/craftsmen',
      icon: Search,
      kicker: t('cn.choose.client.kicker'),
      title: t('cn.choose.client.title'),
      blurb: t('cn.choose.client.blurb'),
      cta: t('cn.choose.client.cta'),
    },
  ];

  return (
    <main
      style={{
        minHeight: 'calc(100vh - 64px)',
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        justifyContent: 'center',
        padding: '4rem 1.5rem',
        background: 'var(--paper)',
      }}
    >
      <div style={{ maxWidth: 1100, width: '100%', textAlign: 'center' }}>
        <p
          className="font-mono"
          style={{
            fontSize: '0.7rem',
            letterSpacing: '0.18em',
            textTransform: 'uppercase',
            color: 'var(--accent)',
            marginBottom: '1.25rem',
          }}
        >
          CraftNow · {t('cn.choose.tagline')}
        </p>
        <h1
          className="serif"
          style={{
            fontSize: 'clamp(2rem, 5vw, 3.5rem)',
            lineHeight: 1.05,
            letterSpacing: '-0.02em',
            color: 'var(--ink)',
            marginBottom: '3rem',
          }}
        >
          {t('cn.choose.headline.lead')}{' '}
          <span style={{ fontStyle: 'italic', color: 'var(--accent)' }}>
            {t('cn.choose.headline.accent')}
          </span>
        </h1>

        <div
          style={{
            display: 'grid',
            gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))',
            gap: '1.5rem',
          }}
        >
          {cards.map((c) => {
            const Icon = c.icon;
            return (
              <Link
                key={c.href}
                href={c.href}
                className="cn-choose-card"
                style={{
                  display: 'flex',
                  flexDirection: 'column',
                  alignItems: 'flex-start',
                  textAlign: 'left',
                  gap: '0.75rem',
                  padding: '2.25rem',
                  border: '1.5px solid var(--ink)',
                  borderRadius: 4,
                  background: 'var(--paper)',
                  color: 'var(--ink)',
                  textDecoration: 'none',
                  transition: 'background 0.2s ease, color 0.2s ease',
                }}
              >
                <Icon size={28} strokeWidth={1.5} />
                <span
                  className="font-mono"
                  style={{
                    fontSize: '0.65rem',
                    letterSpacing: '0.16em',
                    textTransform: 'uppercase',
                    color: 'var(--muted)',
                  }}
                >
                  {c.kicker}
                </span>
                <span
                  className="serif"
                  style={{ fontSize: '1.75rem', letterSpacing: '-0.01em' }}
                >
                  {c.title}
                </span>
                <span style={{ color: 'var(--muted)', lineHeight: 1.5 }}>{c.blurb}</span>
                <span
                  style={{
                    marginTop: '0.75rem',
                    display: 'inline-flex',
                    alignItems: 'center',
                    gap: '0.4rem',
                    fontWeight: 600,
                  }}
                >
                  {c.cta} <ArrowRight size={16} />
                </span>
              </Link>
            );
          })}
        </div>

        <p style={{ marginTop: '2.5rem', color: 'var(--muted)', fontSize: '0.9rem' }}>
          <Link href="/discover" style={{ color: 'var(--muted)', textDecoration: 'underline' }}>
            {t('cn.choose.learnMore')}
          </Link>
        </p>
      </div>
    </main>
  );
}
