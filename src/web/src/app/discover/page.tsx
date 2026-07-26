'use client';

import { useEffect, useMemo, useRef, useState } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_KEYS } from '@/lib/constants';
import { SUBCATEGORIES, TRADE_TO_SLUG, tradeFromPrice } from '@/lib/subcategories';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { imageUrl } from '@/lib/utils';
import { resolveTradeFromQuery } from '@/lib/trade-search';
import { Kicker } from '@/components/editorial/Kicker';
import { SectionHead } from '@/components/editorial/SectionHead';
import { Reveal } from '@/components/editorial/Reveal';
import { Photo } from '@/components/editorial/Photo';
import { Ornament } from '@/components/editorial/Ornament';
import { SearchInput } from '@/components/editorial/SearchInput';
import { CraftsmanCard as CraftsmanCardEditorial } from '@/components/editorial/CraftsmanCard';

// ===========================================================================
// Static visual assets — not user data. Keyed by TradeType so they can be
// linked to dynamic real-data counts below without hardcoding per-tile.
// ===========================================================================

/**
 * Per-trade curated photo + warm tint. Self-hosted in /public/cn-stock (see
 * download note at file end) so the home page never depends on a third-party
 * image host. Deliberately hand-picked (not user uploads) — they set the brand
 * mood for the home page.
 */
const TRADE_VISUAL: Record<TradeType, { img: string; tint: string }> = {
  1: { img: '/cn-stock/trade-plumber.jpg', tint: '#B45E3A' }, // Plumber
  2: { img: '/cn-stock/trade-electrician.jpg', tint: '#C89838' }, // Electrician
  3: { img: '/cn-stock/trade-carpenter.jpg', tint: '#8B5A3C' }, // Carpenter
  4: { img: '/cn-stock/trade-drain.jpg', tint: '#4C6B7B' }, // DrainCleaning
  5: { img: '/cn-stock/trade-handyman.jpg', tint: '#6B6354' }, // Handyman
  6: { img: '/cn-stock/trade-hvac.jpg', tint: '#5B7B8C' }, // HVAC
  7: { img: '/cn-stock/trade-finisher.jpg', tint: '#A8553E' }, // Finisher
};

// How-it-works step photography. One per step, 4:3 frame. Kept here rather
// than in an asset manifest because they're purely editorial and rarely change.
const HOW_IMAGES = [
  '/cn-stock/how-1.jpg',
  '/cn-stock/how-2.jpg',
  '/cn-stock/how-3.jpg',
];

// Editorial section portrait + CTA portrait. Self-hosted in /public/cn-stock so
// the page never depends on a third-party host that can 404 (the previous CTA
// Unsplash URL did exactly that).
const EDITORIAL_IMG = '/cn-stock/editorial.jpg';
const CTA_IMG = '/cn-stock/cta.jpg';

export default function Home() {
  const { t, locale } = useLanguage();
  const router = useRouter();

  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);

  const featRowRef = useRef<HTMLDivElement | null>(null);

  // Single fetch powers both the featured row and the per-trade counts. We ask
  // for up to 100 so the bucketing is representative of the current pool; the
  // home page is not a source of truth for count, just atmosphere.
  useEffect(() => {
    api.craftsmen
      .list({ pageSize: 100 })
      .then((res) => setCraftsmen(res.items))
      .catch(() => setCraftsmen([]))
      .finally(() => setLoading(false));
  }, []);

  // Per-trade counts for the category tiles. Built from whatever page we got.
  const countsByTrade = useMemo(() => {
    const acc: Record<number, number> = {};
    for (const c of craftsmen) {
      for (const trade of c.trades) {
        acc[trade] = (acc[trade] ?? 0) + 1;
      }
    }
    return acc;
  }, [craftsmen]);

  const featured = useMemo(() => craftsmen.slice(0, 8), [craftsmen]);

  // Value strip — honest, launch-appropriate statements that are true regardless
  // of inventory. Deliberately NOT activity numbers: with a brand-new marketplace
  // any real count reads as "0", and fabricated counts (the old 1,247 / 28,900+)
  // contradicted the per-category tiles below. Swap back to real counts once the
  // platform has genuine volume.
  const stats = useMemo(
    () => [
      { num: t('cn.stats.n1'), label: t('cn.stats.l1') },
      { num: t('cn.stats.n2'), label: t('cn.stats.l2') },
      { num: t('cn.stats.n3'), label: t('cn.stats.l3') },
      { num: t('cn.stats.n4'), label: t('cn.stats.l4') },
      { num: t('cn.stats.n5'), label: t('cn.stats.l5') },
    ],
    [t],
  );

  const handleSearchSubmit = (value: string) => {
    const trimmed = value.trim();
    if (!trimmed) {
      router.push('/craftsmen');
      return;
    }
    // The placeholder asks "what do you need help with?" — so a query like
    // "plumbing" or "სანტექნიკი" should find plumbers by trade, not search
    // for a craftsman literally named "plumbing" (which is what the backend's
    // ?search= filter does). Resolve common trade keywords first; fall back
    // to name-search only when the query doesn't match any trade.
    const trade = resolveTradeFromQuery(trimmed);
    if (trade) {
      router.push(`/craftsmen?trade=${trade}`);
    } else {
      router.push(`/craftsmen?search=${encodeURIComponent(trimmed)}`);
    }
  };

  // ---------- HERO copy ----------
  // Two-line headline; italic accent word inside line 1; inline portrait on line 2.
  // Fallback strings cover the common case where `cn.home.*` keys don't exist yet
  // (Phase 8 will formalize them).
  const heroKicker = t('cn.home.heroKicker') || (locale === 'ka' ? 'თბილისი · 2026 წლიდან' : 'Tbilisi · Est. 2026');
  const liveNowLabel = t('cn.home.liveNow') || (locale === 'ka' ? 'ახალი' : 'New');
  const onboardingLabel = t('cn.home.onboarding');
  const heroTitleA = t('cn.home.heroTitleA') || (locale === 'ka' ? 'შენი ოსტატი —' : 'Your trade,');
  const heroTitleB = t('cn.home.heroTitleB') || (locale === 'ka' ? 'ნაპოვნი.' : 'found.');
  const heroTitleC = t('cn.home.heroTitleC') || (locale === 'ka' ? 'ახლო მეზობლის მიერ.' : 'By your neighbors.');
  const heroSubtitle =
    t('cn.home.heroSubtitle') ||
    (locale === 'ka'
      ? 'თბილისის გადამოწმებული ოსტატების კატალოგი. ნამდვილი ადამიანები, ნამდვილი ფასები, ნამდვილი სამუშაო.'
      : 'A curated index of Tbilisi\u2019s verified craftsmen. Real people, real prices, real work \u2014 vetted by hand.');
  const browsePros = t('cn.home.browsePros') || t('craftsmen.title') || 'Browse craftsmen';
  const postJobLabel = t('cn.home.postJob') || t('jobs.postJob') || 'Post a job';
  const searchPlaceholder =
    t('cn.home.searchPlaceholder') || t('hero.searchPlaceholder') || 'What do you need help with?';

  return (
    <div>
      {/* ===================================================================
          HERO
          =================================================================== */}
      <section
        className="home-hero"
        style={{
          position: 'relative',
          paddingTop: 120,
          paddingBottom: 80,
          overflow: 'hidden',
        }}
      >
        <div className="container" style={{ position: 'relative', zIndex: 2 }}>
          {/* Top meta row: kicker on the left, live ticker on the right. */}
          <div
            className="hero-meta"
            style={{
              display: 'flex',
              justifyContent: 'space-between',
              alignItems: 'center',
              marginBottom: 80,
              flexWrap: 'wrap',
              gap: 20,
            }}
          >
            <Kicker>{heroKicker}</Kicker>
            <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
              <Kicker>{liveNowLabel}</Kicker>
              {/* Honest founding badge — a single static statement about the
                  launch, not a fabricated stream of live bookings/reviews. */}
              <div
                className="ticker-pill"
                style={{
                  maxWidth: '100%',
                  background: 'rgba(14,14,14,0.05)',
                  padding: '8px 14px',
                  borderRadius: 999,
                  display: 'flex',
                  alignItems: 'center',
                  gap: 10,
                }}
              >
                <span
                  style={{
                    width: 7,
                    height: 7,
                    borderRadius: 999,
                    background: 'var(--accent)',
                    flexShrink: 0,
                  }}
                  aria-hidden
                />
                <span className="text-xs tracking-[-0.005em]">{onboardingLabel}</span>
              </div>
            </div>
          </div>

          {/* Giant two-line editorial headline. Size nudged down a step from
              its previous clamp(44, 7.5vw, 112) — the earlier ceiling still
              felt shouty in Georgian, and the third line ("ახლო მეზობლის მიერ.")
              is long enough to read as a sentence without competing with an
              inline portrait. */}
          <h1
            className="serif"
            style={{
              fontSize: 'clamp(36px, 6vw, 96px)',
              lineHeight: 1.02,
              margin: 0,
              letterSpacing: '-0.025em',
              fontWeight: 400,
            }}
          >
            <Reveal as="div">
              <span>{heroTitleA} </span>
              <em style={{ color: 'var(--accent)' }}>{heroTitleB}</em>
            </Reveal>
            <Reveal as="div" delay={150}>
              <span>{heroTitleC}</span>
            </Reveal>
          </h1>

          {/* Subtitle + CTAs. 1.2fr/1fr split, stacks below 768px. */}
          <Reveal
            delay={300}
            className="hero-grid"
            style={{
              display: 'grid',
              gridTemplateColumns: '1.2fr 1fr',
              gap: 40,
              marginTop: 60,
              alignItems: 'end',
            }}
          >
            <p
              style={{
                fontSize: 'clamp(16px, 1.3vw, 20px)',
                lineHeight: 1.5,
                margin: 0,
                maxWidth: 560,
                opacity: 0.75,
                letterSpacing: '-0.005em',
              }}
            >
              {heroSubtitle}
            </p>
            <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
              <Link href="/craftsmen">
                <button className="btn btn-primary">
                  {browsePros} <span style={{ fontSize: 16 }}>→</span>
                </button>
              </Link>
              <Link href="/jobs/new">
                <button className="btn btn-secondary">{postJobLabel}</button>
              </Link>
            </div>
          </Reveal>
        </div>

        {/* Search pill, centered under the hero grid. */}
        <div className="container" style={{ position: 'relative', zIndex: 2 }}>
          <Reveal
            delay={500}
            style={{
              marginTop: 72,
              display: 'flex',
              justifyContent: 'center',
            }}
          >
            <SearchInput
              placeholder={searchPlaceholder}
              label={t('cn.home.searchLabel')}
              submitLabel={t('hero.search')}
              onSubmit={handleSearchSubmit}
            />
          </Reveal>
        </div>

        <style>{`
          @media (max-width: 768px) {
            .hero-grid { grid-template-columns: 1fr !important; }
          }
        `}</style>
      </section>

      {/* ===================================================================
          STATS MARQUEE — infinite horizontal scroll
          =================================================================== */}
      <section
        style={{
          borderTop: '1px solid var(--line-soft)',
          borderBottom: '1px solid var(--line-soft)',
          padding: '22px 0',
          overflow: 'hidden',
          background: 'var(--paper-warm)',
        }}
      >
        <div className="marquee-track" style={{ gap: 48, alignItems: 'center' }}>
          {/* 3 repeats so the animation loops seamlessly at -50% translate. */}
          {[0, 1, 2].flatMap((rep) =>
            stats.flatMap((s, idx) => {
              const key = `${rep}-${idx}`;
              return [
                <div
                  key={`${key}-stat`}
                  // Only the first of the three seamless-loop copies is exposed
                  // to assistive tech; the visual duplicates are hidden so screen
                  // readers announce each stat once (audit finding #18).
                  aria-hidden={rep !== 0}
                  style={{ display: 'flex', alignItems: 'baseline', gap: 10, flexShrink: 0 }}
                >
                  <span
                    className="serif"
                    style={{ fontSize: 36, lineHeight: 1, letterSpacing: '-0.02em' }}
                  >
                    {s.num}
                  </span>
                  <span
                    className="mono"
                    style={{
                      fontSize: 11,
                      textTransform: 'uppercase',
                      letterSpacing: '0.08em',
                      opacity: 0.6,
                    }}
                  >
                    {s.label}
                  </span>
                </div>,
                <span
                  key={`${key}-sep`}
                  style={{ fontSize: 20, opacity: 0.4, color: 'var(--accent)', flexShrink: 0 }}
                  aria-hidden
                >
                  ✦
                </span>,
              ];
            }),
          )}
        </div>
      </section>

      {/* ===================================================================
          CATEGORIES — 7 photo tiles; first spans 2 cols.
          =================================================================== */}
      <section className="home-categories" style={{ padding: '140px 0 120px', position: 'relative' }}>
        <div className="container">
          <SectionHead
            kicker={t('cn.home.categoriesKicker') || (locale === 'ka' ? '02 — შვიდი ხელობა' : '02 — Seven trades')}
            title={t('cn.home.categoriesTitle') || (locale === 'ka' ? 'სრული' : 'The full')}
            em={t('cn.home.categoriesTitleEm') || (locale === 'ka' ? 'კატალოგი.' : 'index.')}
            right={
              <Link
                href="/craftsmen"
                className="mono"
                style={{
                  fontSize: 12,
                  textTransform: 'uppercase',
                  letterSpacing: '0.08em',
                  cursor: 'pointer',
                  borderBottom: '1px solid currentColor',
                  paddingBottom: 3,
                }}
              >
                {(t('hero.viewAll') || 'View all')} (7) →
              </Link>
            }
          />

          <div className="cat-grid">
            {ALL_TRADES.map((trade, i) => {
              const visual = TRADE_VISUAL[trade];
              const count = countsByTrade[trade] ?? 0;
              const subs = SUBCATEGORIES[trade];
              // Honest "from" price: lowest fixed-price start, or per-unit (with
              // unit) for trades priced entirely per m². Avoids the old
              // misleading "from ₾3" that was actually a per-metre rate.
              const from = tradeFromPrice(subs);
              return (
                <Reveal key={trade} delay={i * 60}>
                  <Link
                    href={`/services/${TRADE_TO_SLUG[trade]}`}
                    className="cat-card block"
                    style={{
                      position: 'relative',
                      overflow: 'hidden',
                      borderRadius: 20,
                      background: 'var(--ink)',
                      aspectRatio: '4/5',
                      gridColumn: 'span 1',
                    }}
                  >
                    <Photo
                      label={t(`trades.${TRADE_KEYS[trade]}`)}
                      aspect="auto"
                      tint={visual.tint}
                      src={visual.img}
                      dark
                      style={{
                        width: '100%',
                        height: '100%',
                        position: 'absolute',
                        inset: 0,
                        borderRadius: 20,
                      }}
                    />
                    {/* Bottom gradient scrim for text legibility. */}
                    <div
                      style={{
                        position: 'absolute',
                        inset: 0,
                        background:
                          'linear-gradient(180deg, transparent 30%, rgba(0,0,0,0.7) 100%)',
                        pointerEvents: 'none',
                      }}
                    />
                    <div
                      className="mono"
                      style={{
                        position: 'absolute',
                        top: 20,
                        left: 24,
                        fontSize: 11,
                        color: 'rgba(255,255,255,0.7)',
                        letterSpacing: '0.1em',
                      }}
                    >
                      0{i + 1} / 07
                    </div>
                    <div
                      style={{
                        position: 'absolute',
                        top: 20,
                        right: 24,
                        display: 'flex',
                        alignItems: 'center',
                        gap: 8,
                        background: 'rgba(255,255,255,0.1)',
                        backdropFilter: 'blur(10px)',
                        borderRadius: 999,
                        padding: '6px 12px',
                        fontSize: 11,
                        color: 'white',
                      }}
                    >
                      <span className="mono" style={{ letterSpacing: '0.04em' }}>
                        {count > 0
                          ? `${count} ${(t('cn.home.pros') || 'pros').toLowerCase()}`
                          : t('cn.home.joining')}
                      </span>
                    </div>
                    <div
                      style={{
                        position: 'absolute',
                        bottom: 24,
                        left: 28,
                        right: 28,
                        color: 'white',
                      }}
                    >
                      <h3
                        className="serif"
                        style={{
                          fontSize: 36,
                          lineHeight: 0.95,
                          margin: 0,
                          letterSpacing: '-0.02em',
                          fontWeight: 400,
                        }}
                      >
                        {t(`trades.${TRADE_KEYS[trade]}`)}
                      </h3>
                      <div
                        style={{
                          display: 'flex',
                          justifyContent: 'space-between',
                          alignItems: 'end',
                          marginTop: 12,
                          gap: 10,
                        }}
                      >
                        <span
                          className="mono"
                          style={{ fontSize: 11, opacity: 0.8, letterSpacing: '0.04em' }}
                        >
                          {(t('cn.home.from') || 'from').toLowerCase()} {from ? `₾${from.value}${from.unit ? `/${from.unit}` : ''}` : '—'}
                        </span>
                        <span
                          style={{
                            width: 32,
                            height: 32,
                            borderRadius: '50%',
                            background: 'white',
                            color: 'var(--ink)',
                            display: 'flex',
                            alignItems: 'center',
                            justifyContent: 'center',
                            fontSize: 14,
                          }}
                          aria-hidden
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

        <style>{`
          .cat-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 14px; }
          @media (max-width: 900px) {
            .cat-grid { grid-template-columns: repeat(2, 1fr); }
          }
          @media (max-width: 560px) {
            .cat-grid { grid-template-columns: 1fr; }
          }
          .cat-card { transition: transform 0.4s cubic-bezier(.2,.6,.2,1); }
          .cat-card:hover { transform: translateY(-4px); }
        `}</style>
      </section>

      {/* ===================================================================
          HOW IT WORKS — dark inverted section
          =================================================================== */}
      <section
        className="home-how"
        style={{
          background: 'var(--ink)',
          color: 'var(--paper)',
          padding: '140px 0 160px',
          position: 'relative',
        }}
      >
        <div className="container">
          <SectionHead
            kicker={
              <span style={{ color: 'var(--paper)', opacity: 0.55 }}>
                {t('cn.home.howKicker') || '03 — How it works'}
              </span>
            }
            title={
              <span style={{ color: 'var(--paper)' }}>
                {t('cn.home.howTitle') || t('howItWorks.title') || 'How it'}
              </span>
            }
            em={t('cn.home.howTitleEm') || (locale === 'ka' ? 'მარტივად.' : 'works.')}
          />

          <div className="how-grid">
            {[
              {
                n: '01',
                titleKey: 'howItWorks.step1Title',
                descKey: 'howItWorks.step1Desc',
              },
              {
                n: '02',
                titleKey: 'howItWorks.step2Title',
                descKey: 'howItWorks.step2Desc',
              },
              {
                n: '03',
                titleKey: 'howItWorks.step3Title',
                descKey: 'howItWorks.step3Desc',
              },
            ].map((step, i) => (
              <Reveal key={step.n} delay={i * 120} className="how-step">
                <div
                  style={{
                    display: 'flex',
                    alignItems: 'baseline',
                    gap: 12,
                    marginBottom: 24,
                  }}
                >
                  <span
                    className="serif"
                    style={{
                      fontSize: 128,
                      lineHeight: 1,
                      letterSpacing: '-0.04em',
                      color: 'var(--accent)',
                    }}
                  >
                    {step.n}
                  </span>
                </div>
                <Photo
                  label={t(step.titleKey)}
                  aspect="4/3"
                  dark
                  tint="#2A241F"
                  src={HOW_IMAGES[i]}
                  style={{ borderRadius: 14, marginBottom: 24 }}
                />
                <h3
                  className="serif"
                  style={{
                    fontSize: 32,
                    lineHeight: 1.05,
                    letterSpacing: '-0.02em',
                    fontWeight: 400,
                    margin: '0 0 12px',
                  }}
                >
                  {t(step.titleKey)}
                </h3>
                <p
                  style={{
                    fontSize: 15,
                    lineHeight: 1.55,
                    opacity: 0.7,
                    margin: 0,
                    maxWidth: 340,
                  }}
                >
                  {t(step.descKey)}
                </p>
              </Reveal>
            ))}
          </div>
        </div>

        <style>{`
          .how-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 40px; }
          @media (max-width: 900px) { .how-grid { grid-template-columns: 1fr; gap: 56px; } }
        `}</style>
      </section>

      {/* ===================================================================
          FEATURED CRAFTSMEN — horizontal scroll row, real data
          =================================================================== */}
      {(loading || featured.length > 0) && (
        <section className="home-featured" style={{ padding: '140px 0 80px' }}>
          <div className="container">
            <SectionHead
              kicker={t('cn.home.featuredKicker') || '04 — ' + (t('howItWorks.featuredCraftsmen') || 'Featured craftsmen')}
              title={t('cn.home.featuredTitle') || (locale === 'ka' ? 'საუკეთესოები' : 'Hand-picked')}
              em={t('cn.home.featuredTitleEm') || (locale === 'ka' ? 'თბილისიდან.' : 'masters.')}
              right={
                <div style={{ display: 'flex', gap: 8 }}>
                  <button
                    aria-label={t('cn.home.prevCraftsman')}
                    onClick={() =>
                      featRowRef.current?.scrollBy({ left: -360, behavior: 'smooth' })
                    }
                    style={scrollBtn()}
                  >
                    ←
                  </button>
                  <button
                    aria-label={t('cn.home.nextCraftsman')}
                    onClick={() =>
                      featRowRef.current?.scrollBy({ left: 360, behavior: 'smooth' })
                    }
                    style={scrollBtn()}
                  >
                    →
                  </button>
                </div>
              }
            />
          </div>

          {loading ? (
            <div className="container">
              <div className="scroll-row" style={{ display: 'flex', gap: 16, overflow: 'hidden' }}>
                {[0, 1, 2, 3].map((i) => (
                  <div
                    key={i}
                    style={{
                      flex: '0 0 min(320px, calc(100vw - 56px))',
                      aspectRatio: '4/5',
                      borderRadius: 14,
                      background: 'var(--paper-deep)',
                      opacity: 0.5,
                    }}
                    className="pulse"
                  />
                ))}
              </div>
            </div>
          ) : (
            <div
              ref={featRowRef}
              className="scroll-row"
              style={{
                display: 'flex',
                gap: 16,
                overflowX: 'auto',
                padding: '0 28px',
                scrollSnapType: 'x mandatory',
              }}
            >
              {featured.map((c) => (
                <CraftsmanCardEditorial key={c.id} craftsman={c} scrollSnap />
              ))}
              <div style={{ flex: '0 0 28px' }} aria-hidden />
            </div>
          )}
        </section>
      )}

      {/* ===================================================================
          EDITORIAL SPLIT — portrait + philosophy copy
          =================================================================== */}
      <section className="home-editorial" style={{ padding: '100px 0 140px', position: 'relative' }}>
        <div className="container">
          <div className="edit-grid">
            <Reveal>
              <Photo
                /* Decorative mood portrait — the adjacent philosophy copy carries
                   the meaning, so it takes empty alt text (audit finding #19). */
                label=""
                aspect="3/4"
                tint="#6B4A2E"
                src={EDITORIAL_IMG}
                style={{ borderRadius: 14 }}
              />
            </Reveal>
            <Reveal delay={150} className="edit-copy">
              <Kicker className="mb-6">
                {t('cn.home.philosophyKicker') || (locale === 'ka' ? '05 — ფილოსოფია' : '05 — The philosophy')}
              </Kicker>
              <h2
                className="serif"
                style={{
                  fontSize: 'clamp(36px, 5vw, 72px)',
                  lineHeight: 0.98,
                  letterSpacing: '-0.02em',
                  fontWeight: 400,
                  margin: '0 0 32px',
                }}
              >
                {locale === 'ka' ? (
                  <>
                    ოსტატობა{' '}
                    <em style={{ color: 'var(--accent)' }}>
                      ქართულად.
                    </em>
                  </>
                ) : (
                  <>
                    Mastery,{' '}
                    <em style={{ color: 'var(--accent)' }}>
                      the Georgian way.
                    </em>
                  </>
                )}
              </h2>
              <div
                style={{
                  display: 'flex',
                  gap: 12,
                  alignItems: 'center',
                  marginBottom: 28,
                  color: 'var(--accent)',
                }}
              >
                <Ornament />
              </div>
              <p
                style={{
                  fontSize: 17,
                  lineHeight: 1.6,
                  maxWidth: 520,
                  opacity: 0.8,
                  margin: '0 0 20px',
                }}
              >
                {t('cn.home.philosophyP1') ||
                  (locale === 'ka'
                    ? 'თბილისში ოსტატობა თაობებიდან გადაეცემა. ბაბუა შვილიშვილს, მამა შვილს. ჩვენ პატივს ვცემთ ამ ტრადიციას — თითოეულ ოსტატს ვამოწმებთ ხელით, პირადად.'
                    : 'In Tbilisi, a craft is inherited \u2014 grandfather to grandson, father to son. We honor that by verifying every craftsman on our platform personally. No shortcuts, no algorithms pretending to be trust.')}
              </p>
              <p
                style={{
                  fontSize: 17,
                  lineHeight: 1.6,
                  maxWidth: 520,
                  opacity: 0.8,
                  margin: 0,
                }}
              >
                {t('cn.home.philosophyP2') ||
                  (locale === 'ka'
                    ? 'თქვენი ოსტატი — თქვენი მეზობელია. იცით, სად ცხოვრობს, ვის ოჯახიდანაა. აი, ეს არის CraftNow.'
                    : 'Your plumber is your neighbor. You know where he lives, who his father is. That\u2019s CraftNow.')}
              </p>
            </Reveal>
          </div>
        </div>
        <style>{`
          .edit-grid { display: grid; grid-template-columns: 0.9fr 1.1fr; gap: 60px; align-items: center; }
          .edit-copy { padding-left: 20px; }
          @media (max-width: 900px) {
            .edit-grid { grid-template-columns: 1fr; gap: 40px; }
            .edit-copy { padding-left: 0 !important; }
          }
        `}</style>
      </section>

      {/* ===================================================================
          CTA — full-width terracotta panel, portrait + join-as-pro
          =================================================================== */}
      <section className="home-cta" style={{ padding: '0 0 140px' }}>
        <div className="container">
          <Reveal>
            <div
              style={{
                background: 'var(--accent)',
                borderRadius: 28,
                padding: 'clamp(48px, 6vw, 96px)',
                position: 'relative',
                overflow: 'hidden',
                color: 'white',
              }}
            >
              <div
                className="cta-grid"
                style={{
                  position: 'relative',
                  zIndex: 2,
                  display: 'grid',
                  gridTemplateColumns: '1.2fr 1fr',
                  gap: 60,
                  alignItems: 'center',
                }}
              >
                <div>
                  <Kicker
                    className="mb-6"
                    style={{ color: 'white', opacity: 0.7 }}
                  >
                    {t('cn.home.ctaKicker') || (locale === 'ka' ? 'ოსტატებისთვის' : 'For craftsmen')}
                  </Kicker>
                  <h2
                    className="serif"
                    style={{
                      fontSize: 'clamp(40px, 6vw, 96px)',
                      lineHeight: 0.95,
                      fontWeight: 400,
                      letterSpacing: '-0.02em',
                      margin: '0 0 28px',
                    }}
                  >
                    {t('cn.home.ctaTitle') || (locale === 'ka' ? 'იპოვე' : 'Find')}{' '}
                    <em>
                      {t('cn.home.ctaTitleEm') || (locale === 'ka' ? 'კლიენტები.' : 'your clients.')}
                    </em>
                  </h2>
                  <p
                    style={{
                      fontSize: 17,
                      lineHeight: 1.5,
                      opacity: 0.88,
                      maxWidth: 480,
                      margin: '0 0 36px',
                    }}
                  >
                    {t('cn.home.ctaBody') ||
                      t('cta.craftsmanSubtitle') ||
                      (locale === 'ka'
                        ? 'შეუერთდი CraftNow-ს და დაიწყე კლიენტების მიღება უკვე დღეს.'
                        : 'Join CraftNow and start receiving clients today.')}
                  </p>
                  <Link href="/auth/register?role=craftsman">
                    <button
                      className="btn"
                      style={{
                        background: 'white',
                        color: 'var(--accent-ink)',
                        fontWeight: 600,
                      }}
                    >
                      {t('cn.home.joinAsPro') ||
                        t('cta.registerCraftsman') ||
                        (locale === 'ka' ? 'შეუერთდი ოსტატად' : 'Join as a pro')}{' '}
                      →
                    </button>
                  </Link>
                </div>
                <div style={{ display: 'flex', justifyContent: 'center' }}>
                  <Photo
                    /* Decorative CTA portrait — empty alt (audit finding #19). */
                    label=""
                    aspect="1/1"
                    tint="#7A3420"
                    src={CTA_IMG}
                    style={{
                      width: 'min(100%, 380px)',
                      borderRadius: '50%',
                    }}
                  />
                </div>
              </div>
            </div>
          </Reveal>
        </div>
        <style>{`
          @media (max-width: 900px) {
            .cta-grid { grid-template-columns: 1fr !important; gap: 40px !important; }
          }
          @media (max-width: 640px) {
            .cta-grid { gap: 24px !important; }
          }
        `}</style>
      </section>

      {/* Mobile padding overrides for all homepage sections */}
      <style>{`
        @media (max-width: 640px) {
          .home-hero { padding-top: 72px !important; padding-bottom: 48px !important; }
          .hero-meta { margin-bottom: 40px !important; }
          .ticker-pill { display: none; }
          .home-categories { padding: 60px 0 48px !important; }
          .home-how { padding: 60px 0 64px !important; }
          .home-featured { padding: 60px 0 48px !important; }
          .home-editorial { padding: 48px 0 60px !important; }
          .home-cta { padding: 0 0 60px !important; }
        }
      `}</style>
    </div>
  );
}

// Circular hairline prev/next button for the featured scroll row.
function scrollBtn(): React.CSSProperties {
  return {
    width: 44,
    height: 44,
    borderRadius: 999,
    border: '1.5px solid currentColor',
    background: 'transparent',
    cursor: 'pointer',
    color: 'inherit',
    fontSize: 16,
    display: 'inline-flex',
    alignItems: 'center',
    justifyContent: 'center',
  };
}

// Note: the home-page hero/category/CTA imagery is self-hosted under
// /public/cn-stock/*.jpg (same-origin, relative paths) — NOT user uploads — so
// it is passed to <Photo> directly and does NOT go through imageUrl() (which is
// for API-hosted upload URLs). The import is retained for parity with the other
// redesigned pages.
//
// To refresh these assets, re-download into public/cn-stock with matching names:
//   trade-{plumber,electrician,carpenter,drain,handyman,hvac,finisher}.jpg,
//   how-{1,2,3}.jpg, editorial.jpg, cta.jpg
void imageUrl;
