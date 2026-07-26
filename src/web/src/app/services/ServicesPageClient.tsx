'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { ALL_TRADES, TRADE_KEYS } from '@/lib/constants';
import { SUBCATEGORIES, formatSubPrice, tradeFromPrice, type SubCategory } from '@/lib/subcategories';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import type { TradeType } from '@/lib/types';
import { Kicker } from '@/components/editorial/Kicker';
import { SectionHead } from '@/components/editorial/SectionHead';
import { Reveal } from '@/components/editorial/Reveal';
import { Photo } from '@/components/editorial/Photo';

/**
 * Curated stock imagery per trade. The redesign uses real photography rather
 * than emoji — Unsplash fills the role until / unless we shoot our own.
 * Tints are the ones from the reference prototype's `cn/data.jsx`. They show
 * behind the image while it loads (and in place of it if it fails to load).
 */
const TRADE_VISUAL: Record<TradeType, { img: string; tint: string }> = {
  1: { img: 'https://images.unsplash.com/photo-1607472586893-edb57bdc0e39?w=1200&q=75', tint: '#B45E3A' }, // Plumber
  2: { img: 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=1200&q=75', tint: '#C89838' },  // Electrician
  3: { img: 'https://images.unsplash.com/photo-1497219055242-93359eeed651?w=1200&q=75', tint: '#8B5A3C' },  // Carpenter
  4: { img: 'https://images.unsplash.com/photo-1585704032915-c3400ca199e7?w=1200&q=75', tint: '#4C6B7B' },  // DrainCleaning
  5: { img: 'https://images.unsplash.com/photo-1581578731548-c64695cc6952?w=1200&q=75', tint: '#6B6354' },  // Handyman
  6: { img: 'https://images.unsplash.com/photo-1757219525975-03b5984bc6e8?w=1200&q=75', tint: '#5B7B8C' },  // HVAC
  7: { img: 'https://images.unsplash.com/photo-1615529182904-14819c35db37?w=1200&q=75', tint: '#A8553E' },  // Finisher
};

// The 6 tiles that appear in the editorial bento grid. Hand-picked mix of
// trades + specific subs, ordered so the bento reads well. Keyed by subcategory
// `id` so the label stays consistent with the drawer.
interface BentoItem {
  trade: TradeType;
  subId: string;
  size: 'lg' | 'md';
  img: string;
}
const BENTO: BentoItem[] = [
  { trade: 1, subId: 'onkani', size: 'lg', img: 'https://images.unsplash.com/photo-1585704032915-c3400ca199e7?w=1600&q=75' },
  { trade: 2, subId: 'sanatebi', size: 'md', img: 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=1200&q=75' },
  { trade: 7, subId: 'kafel-metlakhi', size: 'md', img: 'https://images.unsplash.com/photo-1615529182904-14819c35db37?w=1200&q=75' },
  { trade: 5, subId: 'tv-montaji', size: 'md', img: 'https://images.unsplash.com/photo-1586024486164-ce9b3d87e09f?w=1200&q=75' },
  { trade: 6, subId: 'kondicioneri', size: 'lg', img: 'https://images.unsplash.com/photo-1757219525975-03b5984bc6e8?w=1600&q=75' },
  { trade: 3, subId: 'karis-montaji', size: 'md', img: 'https://images.unsplash.com/photo-1536160885591-301854e2ed04?w=1200&q=75' },
];

// Sub-services are currently fixed in `SUBCATEGORIES`. Mark a subset as
// "in demand" for visual emphasis — derived from the subcategory id so it
// survives copy changes. Easy to upgrade later to a real demand signal.
const IN_DEMAND_SUB_IDS = new Set([
  'onkani', 'karis-montaji', 'sanatebi', 'kafel-metlakhi', 'tv-montaji', 'kondicioneri',
]);

export default function ServicesPageClient() {
  const { t } = useLanguage();
  const [counts, setCounts] = useState<Partial<Record<TradeType, number>>>({});
  const [ratings, setRatings] = useState<Partial<Record<TradeType, number>>>({});
  const [hoverIdx, setHoverIdx] = useState<number | null>(null);
  const [openTrade, setOpenTrade] = useState<TradeType | null>(null);

  // Fetch craftsman counts + avg rating per trade on mount. Seven parallel
  // fetches — fine for current scale; watch in production and batch if needed.
  useEffect(() => {
    let cancelled = false;
    Promise.all(
      ALL_TRADES.map(async (trade) => {
        try {
          const res = await api.craftsmen.list({ trade, pageSize: 100 });
          const available = res.items.filter((c) => c.isAvailable).length;
          const avg = res.items.length > 0
            ? res.items.reduce((sum, c) => sum + c.averageRating, 0) / res.items.length
            : 0;
          return { trade, available, avg };
        } catch {
          return { trade, available: 0, avg: 0 };
        }
      }),
    ).then((results) => {
      if (cancelled) return;
      const nextCounts: Partial<Record<TradeType, number>> = {};
      const nextRatings: Partial<Record<TradeType, number>> = {};
      for (const r of results) {
        nextCounts[r.trade] = r.available;
        nextRatings[r.trade] = r.avg;
      }
      setCounts(nextCounts);
      setRatings(nextRatings);
    });
    return () => { cancelled = true; };
  }, []);

  const renderPriceRange = (sub: SubCategory): string => formatSubPrice(sub.priceRange);

  // The category rows open a details modal, so they are disclosure controls, not
  // links. They contain an <h2>, which isn't valid inside <button>, so we expose
  // them as role="button" with keyboard activation instead (audit finding #11).
  const openTradeOnKey = (trade: TradeType) => (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      setOpenTrade(trade);
    }
  };

  return (
    <div className="page" style={{ paddingTop: 'clamp(48px, 8vw, 88px)', color: 'var(--ink)' }}>
      {/* ============ HERO ============ */}
      <section
        style={{
          padding: '60px 0 40px',
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <div className="container">
          <div className="flex justify-between items-end gap-10 flex-wrap">
            <div>
              <Kicker className="mb-5">
                {t('nav.services')} · 7
              </Kicker>
              <h1
                className="serif m-0 font-normal"
                style={{
                  // Fluid type from 320px → 1440px+. Georgian words run
                  // 1.3-1.5x wider than English so we keep the minimum low
                  // enough that the longest Georgian headline wraps cleanly
                  // on any phone.
                  fontSize: 'clamp(28px, 5vw + 8px, 96px)',
                  lineHeight: 1.05,
                  letterSpacing: '-0.025em',
                  maxWidth: 1000,
                }}
              >
                {t('services.title')}{' '}
                <em style={{ color: 'var(--accent)' }}>
                  {t('services.subtitle')}
                </em>
              </h1>
            </div>

            {/* 3-stat strip */}
            <div className="flex gap-5 md:gap-10 flex-wrap">
              {[
                { n: ALL_TRADES.reduce((s, t) => s + SUBCATEGORIES[t].length, 0).toString(), k: t('nav.services') },
                { n: '₾30', k: t('common.price') },
                { n: ALL_TRADES.length.toString(), k: t('cn.stats.l2') },
              ].map((s, i) => (
                <div key={i}>
                  <div
                    className="serif"
                    style={{ fontSize: 'clamp(24px, 4vw + 4px, 48px)', lineHeight: 1, letterSpacing: '-0.02em' }}
                  >
                    {s.n}
                  </div>
                  <div
                    className="font-mono uppercase tracking-[0.08em] opacity-55"
                    style={{ fontSize: 10, marginTop: 6 }}
                  >
                    {s.k}
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>
      </section>

      {/* ============ INDEX TABLE ============ */}
      <section
        style={{
          padding: '40px 0 20px',
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <div className="container">
          {/* Column headers — mono, muted — hidden on mobile */}
          <div
            className="hidden md:grid font-mono uppercase opacity-50"
            style={{
              gridTemplateColumns: '60px 1fr 120px 120px 120px 60px',
              padding: '14px 0',
              fontSize: 10,
              letterSpacing: '0.1em',
            }}
          >
            <span>№</span>
            <span>{t('nav.services')}</span>
            <span className="text-right">{t('craftsmen.title')}</span>
            <span className="text-right">{t('services.nServices')}</span>
            <span className="text-right">{t('common.price')}</span>
            <span />
          </div>

          {ALL_TRADES.map((trade, i) => {
            const hovered = hoverIdx === i;
            const visual = TRADE_VISUAL[trade];
            const subs = SUBCATEGORIES[trade];
            const availableCount = counts[trade] ?? 0;
            const avg = ratings[trade] ?? 0;
            // `from` price — lowest fixed-price start (falls back to per-unit,
            // with the unit shown, for trades priced entirely per m²).
            const from = tradeFromPrice(subs);
            const fromPriceStr = from
              ? `₾${from.value}${from.unit ? `/${from.unit}` : ''}`
              : '—';

            return (
              <Reveal key={trade} delay={i * 40}>
                {/* Desktop: 6-column grid */}
                <div
                  role="button"
                  tabIndex={0}
                  aria-haspopup="dialog"
                  aria-label={t(`trades.${TRADE_KEYS[trade]}`)}
                  onKeyDown={openTradeOnKey(trade)}
                  onMouseEnter={() => setHoverIdx(i)}
                  onMouseLeave={() => setHoverIdx(null)}
                  onClick={() => setOpenTrade(trade)}
                  className="hidden md:grid items-center cursor-pointer relative overflow-hidden transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-amber-500"
                  style={{
                    gridTemplateColumns: '60px 1fr 120px 120px 120px 60px',
                    padding: '26px 0',
                    borderTop: '1px solid var(--line-soft)',
                    transitionDuration: '0.35s',
                    transitionTimingFunction: 'cubic-bezier(.2,.6,.2,1)',
                    background: hovered ? 'rgba(14,14,14,0.03)' : 'transparent',
                  }}
                >
                  <span className="font-mono text-[12px] opacity-55">
                    {String(i + 1).padStart(2, '0')}
                  </span>

                  <div className="flex items-center gap-5 min-w-0">
                    <Photo
                      label=""
                      aspect="1/1"
                      tint={visual.tint}
                      src={visual.img}
                      className="rounded-[10px] flex-shrink-0 transition-all"
                      style={{
                        width: hovered ? 88 : 56,
                        height: hovered ? 88 : 56,
                        transitionDuration: '0.35s',
                        transitionTimingFunction: 'cubic-bezier(.2,.6,.2,1)',
                      }}
                    />
                    <div className="min-w-0">
                      <h2
                        className="serif m-0 font-normal transition-all"
                        style={{
                          fontSize: hovered ? 56 : 40,
                          lineHeight: 1,
                          letterSpacing: '-0.02em',
                          fontStyle: hovered ? 'italic' : 'normal',
                          color: hovered ? 'var(--accent)' : 'var(--ink)',
                          transitionDuration: '0.35s',
                          transitionTimingFunction: 'cubic-bezier(.2,.6,.2,1)',
                        }}
                      >
                        {t(`trades.${TRADE_KEYS[trade]}`)}
                      </h2>
                      <div className="text-[12px] opacity-55 mt-1.5">
                        {availableCount > 0
                          ? `${availableCount} ${t('craftsmen.availableOnly').toLowerCase()} · avg ${avg.toFixed(2)}★`
                          : `${subs.length} ${t('services.nServices')}`}
                      </div>
                    </div>
                  </div>

                  <div className="serif text-right" style={{ fontSize: 16 }}>
                    {counts[trade] ?? '—'}
                  </div>
                  <div className="serif text-right" style={{ fontSize: 16 }}>
                    {subs.length}
                  </div>
                  <div className="serif text-right" style={{ fontSize: 16 }}>
                    {fromPriceStr}
                    <span className="font-mono opacity-50 ml-0.5" style={{ fontSize: 10 }}>/h</span>
                  </div>
                  <div
                    className="text-right"
                    style={{ color: 'var(--accent)', fontSize: 22 }}
                  >
                    →
                  </div>
                </div>

                {/* Mobile: simplified row */}
                <div
                  role="button"
                  tabIndex={0}
                  aria-haspopup="dialog"
                  aria-label={t(`trades.${TRADE_KEYS[trade]}`)}
                  onKeyDown={openTradeOnKey(trade)}
                  onClick={() => setOpenTrade(trade)}
                  className="flex md:hidden items-center gap-4 cursor-pointer relative overflow-hidden focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-amber-500"
                  style={{
                    padding: '18px 0',
                    borderTop: '1px solid var(--line-soft)',
                  }}
                >
                  <span className="font-mono text-[11px] opacity-55 w-6 flex-shrink-0">
                    {String(i + 1).padStart(2, '0')}
                  </span>
                  <Photo
                    label=""
                    aspect="1/1"
                    tint={visual.tint}
                    src={visual.img}
                    className="rounded-[8px] flex-shrink-0"
                    style={{ width: 48, height: 48 }}
                  />
                  <div className="min-w-0 flex-1">
                    <h2
                      className="serif m-0 font-normal"
                      style={{
                        fontSize: 'clamp(22px, 3vw + 10px, 36px)',
                        lineHeight: 1.1,
                        letterSpacing: '-0.02em',
                        color: 'var(--ink)',
                      }}
                    >
                      {t(`trades.${TRADE_KEYS[trade]}`)}
                    </h2>
                    <div className="text-[11px] opacity-55 mt-1">
                      {subs.length} {t('services.nServices')} · {fromPriceStr}
                    </div>
                  </div>
                  <div
                    className="flex-shrink-0"
                    style={{ color: 'var(--accent)', fontSize: 20 }}
                  >
                    →
                  </div>
                </div>
              </Reveal>
            );
          })}
        </div>
      </section>

      {/* ============ FEATURED BENTO ============ */}
      <section className="py-10 md:pt-[140px] md:pb-[120px]">
        <div className="container">
          <SectionHead
            kicker={`02 — ${t('hero.popularServices')}`}
            title={t('services.featuredTitle')}
            em={t('services.featuredEm')}
          />

          <div
            className="grid gap-3.5 grid-cols-1 sm:grid-cols-2 lg:grid-cols-4"
            style={{
              gridAutoRows: 'minmax(200px, 280px)',
            }}
          >
            {BENTO.map((item, i) => {
              const sub = SUBCATEGORIES[item.trade].find((s) => s.id === item.subId);
              if (!sub) return null;
              const spanStyle = item.size === 'lg'
                ? { gridColumn: 'span 2', gridRow: 'span 2' }
                : { gridColumn: 'span 2' };

              // Trade-specific tint as the card's base color so if Unsplash
              // throttles, 404s, or the network drops, the tile still reads as
              // a deliberately-designed dark panel (with its white text + scrim
              // still legible) instead of showing Chrome's broken-image icon.
              const tileTint = TRADE_VISUAL[item.trade]?.tint ?? '#1A1917';
              return (
                <Reveal key={i} delay={(i % 3) * 80} style={spanStyle}>
                  <Link
                    href={`/craftsmen?trade=${item.trade}`}
                    className="block relative overflow-hidden rounded-[16px] h-full cursor-pointer"
                    style={{ background: tileTint }}
                  >
                    {/* eslint-disable-next-line @next/next/no-img-element */}
                    <img
                      src={item.img}
                      alt={t(sub.nameKey)}
                      loading="lazy"
                      decoding="async"
                      className="absolute inset-0 w-full h-full object-cover transition-transform duration-500"
                      onMouseEnter={(e) => { e.currentTarget.style.transform = 'scale(1.05)'; }}
                      onMouseLeave={(e) => { e.currentTarget.style.transform = 'scale(1)'; }}
                      // Hide the <img> element when the source fails so Chrome
                      // doesn't render its broken-image icon on top of our card.
                      // The tinted background on the Link stays visible.
                      onError={(e) => { (e.currentTarget as HTMLImageElement).style.display = 'none'; }}
                    />
                    <div
                      className="absolute inset-0"
                      style={{
                        background: 'linear-gradient(180deg, transparent 45%, rgba(0,0,0,0.8) 100%)',
                      }}
                    />
                    <div className="absolute top-5 left-5 right-5 flex justify-between text-white">
                      <span className="font-mono uppercase opacity-75 tracking-[0.08em]" style={{ fontSize: 10 }}>
                        {t(`trades.${TRADE_KEYS[item.trade]}`)}
                      </span>
                      {IN_DEMAND_SUB_IDS.has(sub.id) && (
                        <span
                          className="text-[10px] font-semibold px-2 py-0.5 rounded-full"
                          style={{ background: 'var(--accent)', color: '#fff' }}
                        >
                          {t('urgency.urgent') !== 'urgency.urgent' ? t('urgency.urgent').toLowerCase() : 'in demand'}
                        </span>
                      )}
                    </div>
                    <div className="absolute bottom-5 left-5 right-5 text-white">
                      <h3
                        className="serif m-0 font-normal"
                        style={{
                          fontSize: item.size === 'lg' ? 44 : 28,
                          lineHeight: 1,
                          letterSpacing: '-0.02em',
                        }}
                      >
                        {t(sub.nameKey)}
                      </h3>
                      <div className="flex justify-between items-end mt-3.5">
                        <span style={{ fontSize: 13, opacity: 0.85 }}>
                          {renderPriceRange(sub)}
                        </span>
                        <span
                          className="flex items-center justify-center rounded-full"
                          style={{ width: 32, height: 32, background: '#fff', color: 'var(--ink)', fontSize: 14 }}
                        >
                          →
                        </span>
                      </div>
                    </div>
                  </Link>
                </Reveal>
              );
            })}
          </div>
        </div>
      </section>

      {/* ============ PRICING TRANSPARENCY ============ */}
      <section
        style={{
          padding: 'clamp(48px, 10vw, 120px) 0',
          background: 'var(--paper-warm)',
          borderTop: '1px solid var(--line-soft)',
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <div className="container">
          <SectionHead
            kicker={`03 — ${t('common.price')}`}
            title={t('jobs.noBudget')}
            em={t('common.price')}
          />

          <div className="grid grid-cols-1 md:grid-cols-2 gap-3.5">
            {ALL_TRADES.slice(0, 6).map((trade, i) => {
              const subs = SUBCATEGORIES[trade];
              const list = subs.slice(0, 5);
              const visual = TRADE_VISUAL[trade];

              return (
                <Reveal key={trade} delay={(i % 2) * 80}>
                  <div
                    className="rounded-[14px] p-7 h-full"
                    style={{
                      background: 'var(--paper)',
                      border: '1px solid var(--line-soft)',
                    }}
                  >
                    <div className="flex items-center gap-3.5 mb-6">
                      <span
                        className="inline-block rounded-full"
                        style={{ width: 10, height: 10, background: visual.tint }}
                      />
                      <h3
                        className="serif m-0 font-normal"
                        style={{ fontSize: 34, lineHeight: 1, letterSpacing: '-0.02em' }}
                      >
                        {t(`trades.${TRADE_KEYS[trade]}`)}
                      </h3>
                      <span className="font-mono text-[11px] opacity-50 ml-auto">
                        {subs.length} {t('services.nServices')}
                      </span>
                    </div>
                    {list.map((sub, j) => (
                      <div
                        key={sub.id}
                        className="flex justify-between items-baseline py-3 text-[14px]"
                        style={{ borderTop: j > 0 ? '1px solid var(--line-soft)' : 'none' }}
                      >
                        <span>{t(sub.nameKey)}</span>
                        <span className="font-mono opacity-75">{renderPriceRange(sub)}</span>
                      </div>
                    ))}
                    {subs.length > 5 && (
                      <button
                        onClick={() => setOpenTrade(trade)}
                        className="marker-link font-mono uppercase text-[11px] mt-4 tracking-[0.08em] pb-[3px] cursor-pointer bg-transparent border-0 p-0"
                        style={{ color: 'var(--accent)' }}
                      >
                        {t('services.moreServices', { count: subs.length - 5 })}
                      </button>
                    )}
                  </div>
                </Reveal>
              );
            })}
          </div>
        </div>
      </section>

      {/* ============ CTA ============ */}
      <section style={{ padding: 'clamp(48px, 10vw, 140px) 0' }}>
        <div className="container text-center">
          <Reveal>
            <Kicker className="mb-6 inline-block">
              04 — {t('jobs.postJob')}
            </Kicker>
            <h2
              className="serif m-0 font-normal"
              style={{
                fontSize: 'clamp(36px, 5.5vw, 88px)',
                lineHeight: 1.02,
                letterSpacing: '-0.025em',
                marginBottom: 32,
              }}
            >
              {t('services.ctaLead')}{' '}
              <em style={{ color: 'var(--accent)' }}>
                {t('jobs.postJob')}
              </em>
            </h2>
            <p
              className="opacity-70 mx-auto leading-[1.55]"
              style={{ fontSize: 17, maxWidth: 520, marginBottom: 40 }}
            >
              {t('jobNew.subtitle')}
            </p>
            <Link
              href="/jobs/new"
              className="btn btn-primary"
              style={{ fontSize: 15, padding: '16px 28px' }}
            >
              {t('jobs.postJob')} →
            </Link>
          </Reveal>
        </div>
      </section>

      {/* ============ DRAWER ============ */}
      {openTrade !== null && (
        <div
          className="fixed inset-0 z-[80]"
          style={{ background: 'rgba(14,14,14,0.55)', backdropFilter: 'blur(6px)', animation: 'fadeSlide 0.3s ease' }}
          onClick={() => setOpenTrade(null)}
        >
          <div
            role="dialog"
            aria-modal="true"
            aria-label={t(`trades.${TRADE_KEYS[openTrade]}`)}
            onClick={(e) => e.stopPropagation()}
            className="absolute top-0 right-0 bottom-0 overflow-y-auto"
            style={{
              width: 'min(560px, 100%)',
              background: 'var(--paper)',
              padding: '40px 40px 60px',
              animation: 'slideInDrawer 0.35s cubic-bezier(.2,.6,.2,1)',
            }}
          >
            <div className="flex justify-between items-center mb-8">
              <Kicker>{t('nav.services')}</Kicker>
              <button
                onClick={() => setOpenTrade(null)}
                className="rounded-full cursor-pointer bg-transparent text-[18px] flex items-center justify-center"
                style={{
                  width: 36, height: 36,
                  border: '1px solid var(--line-soft)',
                  color: 'var(--ink)',
                }}
                aria-label="Close"
              >
                ×
              </button>
            </div>
            <h2
              className="serif m-0 font-normal mb-2"
              style={{ fontSize: 56, lineHeight: 0.95, letterSpacing: '-0.03em' }}
            >
              <em style={{ color: 'var(--accent)' }}>
                {t(`trades.${TRADE_KEYS[openTrade]}`)}
              </em>
            </h2>
            <p className="text-[14px] opacity-60 mb-9">
              {counts[openTrade] ?? '—'} {t('craftsmen.availableOnly').toLowerCase()}
            </p>

            {SUBCATEGORIES[openTrade].map((sub) => (
              <Link
                key={sub.id}
                href={`/craftsmen?trade=${openTrade}`}
                onClick={() => setOpenTrade(null)}
                className="flex justify-between items-center gap-5 py-4 cursor-pointer transition-[padding] hover:pl-2"
                style={{ borderTop: '1px solid var(--line-soft)' }}
              >
                <div>
                  <div
                    className="serif"
                    style={{ fontSize: 22, lineHeight: 1.1, letterSpacing: '-0.01em', color: 'var(--ink)' }}
                  >
                    {t(sub.nameKey)}
                  </div>
                  {IN_DEMAND_SUB_IDS.has(sub.id) && (
                    <div className="font-mono uppercase tracking-[0.05em] opacity-50 mt-1.5" style={{ fontSize: 10 }}>
                      high demand
                    </div>
                  )}
                </div>
                <div className="text-right flex-shrink-0">
                  <div className="serif" style={{ fontSize: 22, color: 'var(--ink)' }}>
                    {renderPriceRange(sub)}
                  </div>
                </div>
                <span style={{ color: 'var(--accent)', fontSize: 20 }}>→</span>
              </Link>
            ))}

            <Link
              href={`/craftsmen?trade=${openTrade}`}
              onClick={() => setOpenTrade(null)}
              className="btn btn-primary w-full block text-center mt-8"
            >
              {counts[openTrade] ?? SUBCATEGORIES[openTrade].length}{' '}
              {t(`trades.${TRADE_KEYS[openTrade]}`)} →
            </Link>
          </div>
        </div>
      )}

      {/* Drawer slide-in keyframe — inline because only used here */}
      <style jsx global>{`
        @keyframes slideInDrawer {
          from { transform: translateX(100%); }
          to { transform: none; }
        }
      `}</style>
    </div>
  );
}
