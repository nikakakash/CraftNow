'use client';

import { Suspense, useCallback, useEffect, useMemo, useState } from 'react';
import dynamic from 'next/dynamic';
import { useSearchParams, useRouter } from 'next/navigation';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_KEYS } from '@/lib/constants';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { Button } from '@/components/ui/Button';
import { TradeFilter } from '@/components/craftsmen/TradeFilter';
import { Kicker } from '@/components/editorial/Kicker';
import { Chip } from '@/components/editorial/Chip';
import { Reveal } from '@/components/editorial/Reveal';
import { ProRow } from '@/components/editorial/ProRow';

// Dynamic-import the Leaflet map — Next.js can't SSR code that touches `window`.
// Placeholder is a tinted paper block at the same 520px height so the layout
// doesn't jump when the chunk resolves.
const CraftsmenMap = dynamic(
  () => import('@/components/craftsmen/CraftsmenMap').then((m) => m.CraftsmenMap),
  {
    ssr: false,
    loading: () => (
      <div
        className="h-[520px] rounded-xl animate-pulse"
        style={{ background: 'var(--paper-warm)' }}
      />
    ),
  },
);

type SortOption = 'rating' | 'name' | 'reviews';
// Grid view was removed by product decision — the list view already gives
// enough visual density for a small-ish roster of pros and makes each row's
// trade/rating/rate readable at a glance. Map stays as the spatial view.
type ViewMode = 'list' | 'map';

function CraftsmenContent({ lockedTrade }: { lockedTrade?: TradeType }) {
  const searchParams = useSearchParams();
  const router = useRouter();
  const { t } = useLanguage();

  const tradeParam = searchParams.get('trade');
  const searchParam = searchParams.get('search') || '';
  // On a readable trade route the trade is fixed by the path; otherwise read it
  // from ?trade=.
  const initialTrade = lockedTrade ?? (() => {
    const raw = Number(tradeParam);
    return ALL_TRADES.includes(raw as TradeType) ? (raw as TradeType) : null;
  })();
  // Heading names the specific trade on a locked landing route.
  const headingLabel = lockedTrade ? t(`trades.${TRADE_KEYS[lockedTrade]}`) : t('craftsmen.title');

  const [selectedTrade, setSelectedTrade] = useState<TradeType | null>(initialTrade);
  const [searchQuery, setSearchQuery] = useState(searchParam);
  const [debouncedSearch, setDebouncedSearch] = useState(searchParam);
  const [sortBy, setSortBy] = useState<SortOption>('rating');
  const [availableOnly, setAvailableOnly] = useState(false);
  const [verifiedOnly, setVerifiedOnly] = useState(false);
  const [viewMode, setViewMode] = useState<ViewMode>('list');
  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  const hasMore = craftsmen.length < totalCount;

  // Debounce the search input so we aren't firing a request per keystroke.
  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(searchQuery), 300);
    return () => clearTimeout(timer);
  }, [searchQuery]);

  const fetchCraftsmen = useCallback(
    async (trade: TradeType | null, search: string, requestedPage: number) => {
      const isFirstPage = requestedPage === 1;
      if (isFirstPage) setLoading(true); else setLoadingMore(true);
      try {
        const params: { trade?: TradeType; search?: string; page: number } = { page: requestedPage };
        if (trade) params.trade = trade;
        if (search.trim()) params.search = search.trim();
        const data = await api.craftsmen.list(params);
        // Append on subsequent pages so "load more" grows the list instead of
        // replacing it. This page used to never send `page` at all, which silently
        // capped the whole browse experience at the API's default first 20.
        setCraftsmen((prev) => (isFirstPage ? data.items : [...prev, ...data.items]));
        setTotalCount(data.totalCount);
      } catch {
        if (isFirstPage) {
          setCraftsmen([]);
          setTotalCount(0);
        }
      } finally {
        if (isFirstPage) setLoading(false); else setLoadingMore(false);
      }
    },
    [],
  );

  useEffect(() => {
    setPage(1);
    fetchCraftsmen(selectedTrade, debouncedSearch, 1);
  }, [selectedTrade, debouncedSearch, fetchCraftsmen]);

  const handleLoadMore = () => {
    const next = page + 1;
    setPage(next);
    fetchCraftsmen(selectedTrade, debouncedSearch, next);
  };

  // Push the current filter state into the URL so a link can be shared or
  // bookmarked and back-nav works.
  const updateUrl = useCallback(
    (trade: TradeType | null, search: string) => {
      // On a readable trade route we must not rewrite the URL to /craftsmen?...
      // (that would bounce the user off the canonical /craftsmen/trade/[slug]).
      if (lockedTrade) return;
      const params = new URLSearchParams();
      if (trade) params.set('trade', String(trade));
      if (search.trim()) params.set('search', search.trim());
      router.replace(`/craftsmen${params.toString() ? `?${params}` : ''}`, { scroll: false });
    },
    [router, lockedTrade],
  );

  const handleTradeSelect = (trade: TradeType | null) => {
    // Changing the trade on a locked landing route leaves it for the interactive
    // base page rather than desyncing the path from the shown results.
    if (lockedTrade && trade !== lockedTrade) {
      router.push(`/craftsmen${trade ? `?trade=${trade}` : ''}`);
      return;
    }
    setSelectedTrade(trade);
    updateUrl(trade, debouncedSearch);
  };

  useEffect(() => {
    updateUrl(selectedTrade, debouncedSearch);
  }, [debouncedSearch, selectedTrade, updateUrl]);

  // Per-trade counts for the filter-chip badges. Counts reflect the current
  // fetched set, which already has server-side trade filtering applied; so
  // when a trade is selected, counts for other trades will be 0 — that's fine.
  const tradeCounts = useMemo<Partial<Record<TradeType | 'all', number>>>(() => {
    const out: Partial<Record<TradeType | 'all', number>> = { all: craftsmen.length };
    for (const trade of ALL_TRADES) {
      out[trade] = craftsmen.filter((c) => c.trades.includes(trade)).length;
    }
    return out;
  }, [craftsmen]);

  // Client-side filter + sort. Note these only apply to the pages loaded so far —
  // "available only" narrows what's on screen, not what's on the server. Same
  // trade-off the jobs page makes with its distance sort. Move these server-side
  // if the roster grows past a few hundred.
  const filteredAndSorted = useMemo(() => {
    let result = [...craftsmen];
    if (availableOnly) result = result.filter((c) => c.isAvailable);
    if (verifiedOnly) result = result.filter((c) => c.isVerified);
    switch (sortBy) {
      case 'rating':
        result.sort((a, b) => b.averageRating - a.averageRating);
        break;
      case 'name':
        result.sort((a, b) => a.fullName.localeCompare(b.fullName));
        break;
      case 'reviews':
        result.sort((a, b) => b.reviewCount - a.reviewCount);
        break;
    }
    return result;
  }, [craftsmen, availableOnly, verifiedOnly, sortBy]);

  const viewLabels: Record<ViewMode, string> = {
    list: t('craftsmen.listView'),
    map: t('craftsmen.mapView'),
  };

  return (
    <>
      {/* ============ HEADER ============ */}
      <section
        style={{
          padding: '40px 0 20px',
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <div className="container">
          <div className="flex justify-between items-end gap-8 flex-wrap">
            <div>
              <Kicker className="mb-4">
                {headingLabel} · {t('footer.location')}
              </Kicker>
              <h1
                className="serif m-0 font-normal"
                style={{
                  fontSize: 'clamp(40px, 6vw, 88px)',
                  lineHeight: 1.02,
                  letterSpacing: '-0.025em',
                }}
              >
                {headingLabel}{' '}
                <em style={{ color: 'var(--accent)' }}>
                  {t('footer.location').split(',')[0]}
                </em>
              </h1>
              <p className="text-[14px] opacity-65 m-0 mt-5">
                {craftsmen.length} {t('craftsmen.verified').toLowerCase()}
                {' · '}
                {t('craftsmen.subtitle')}
              </p>
            </div>

            {/* View toggle pill — Grid / List / Map */}
            <div
              className="inline-flex items-center gap-0.5 rounded-full p-0.5"
              style={{ border: '1px solid var(--line-soft)' }}
              role="tablist"
              aria-label="view mode"
            >
              {(['list', 'map'] as const).map((v) => (
                <button
                  key={v}
                  role="tab"
                  aria-selected={viewMode === v}
                  onClick={() => setViewMode(v)}
                  className="rounded-full font-mono uppercase cursor-pointer border-0 font-inherit transition-colors"
                  style={{
                    padding: '8px 18px',
                    fontSize: 12,
                    letterSpacing: '0.06em',
                    fontWeight: 500,
                    background: viewMode === v ? 'var(--ink)' : 'transparent',
                    color: viewMode === v ? 'var(--paper)' : 'var(--ink)',
                  }}
                >
                  {viewLabels[v]}
                </button>
              ))}
            </div>
          </div>
        </div>
      </section>

      {/* ============ STICKY FILTER BAR ============ */}
      <section
        className="sticky z-20"
        style={{
          top: 72,
          padding: '20px 0',
          borderBottom: '1px solid var(--line-soft)',
          background: 'var(--paper)',
        }}
      >
        <div className="container">
          <div className="flex flex-col gap-3 md:flex-row md:items-center md:flex-wrap">
            {/* Trade chips — full width on mobile, flex-1 on desktop */}
            <div className="w-full md:w-auto md:flex-1 md:min-w-[240px]">
              <TradeFilter
                selected={selectedTrade}
                onSelect={handleTradeSelect}
                counts={tradeCounts}
              />
            </div>

            {/* Search + sort + toggles — own row on mobile, inline on desktop */}
            <div className="flex items-center gap-3 flex-wrap">
              <div className="relative flex-1 md:flex-none">
                <input
                  type="text"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  placeholder={t('craftsmen.searchPlaceholder')}
                  // M21: 100-char cap matches hero search — keeps pasted junk
                  // out of the ILIKE query that backs /craftsmen?search=.
                  maxLength={100}
                  className="w-full md:w-[220px] pl-4 pr-10 py-2 text-[13px] bg-transparent focus:outline-none rounded-full"
                  style={{
                    border: '1px solid var(--line-soft)',
                    color: 'var(--ink)',
                  }}
                />
                {searchQuery && (
                  <button
                    onClick={() => setSearchQuery('')}
                    className="absolute right-3 top-1/2 -translate-y-1/2 opacity-50 hover:opacity-100 transition-opacity bg-transparent border-0 cursor-pointer"
                    style={{ color: 'var(--ink)' }}
                    aria-label="Clear search"
                  >
                    ✕
                  </button>
                )}
              </div>

              <select
                value={sortBy}
                onChange={(e) => setSortBy(e.target.value as SortOption)}
                className="py-2 px-4 text-[13px] rounded-full cursor-pointer font-inherit"
                style={{
                  border: '1px solid var(--line-soft)',
                  background: 'transparent',
                  color: 'var(--ink)',
                }}
              >
                <option value="rating">{t('craftsmen.sortByRating')}</option>
                <option value="name">{t('craftsmen.sortByName')}</option>
                <option value="reviews">{t('craftsmen.sortByReviews')}</option>
              </select>

              <Chip active={availableOnly} onClick={() => setAvailableOnly((v) => !v)}>
                {t('craftsmen.availableOnly')}
              </Chip>
              <Chip active={verifiedOnly} onClick={() => setVerifiedOnly((v) => !v)}>
                {t('craftsmen.verifiedOnly')}
              </Chip>
            </div>
          </div>
        </div>
      </section>

      {/* ============ BODY ============ */}
      <section style={{ padding: viewMode === 'map' ? '40px 0 120px' : '50px 0 120px' }}>
        <div className="container">
          {loading ? (
            <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-6">
              {[1, 2, 3, 4, 5, 6, 7, 8].map((i) => (
                <div
                  key={i}
                  className="rounded-[14px] aspect-[4/5] animate-pulse"
                  style={{ background: 'var(--paper-warm)' }}
                />
              ))}
            </div>
          ) : filteredAndSorted.length === 0 ? (
            <div className="text-center py-20">
              <Kicker className="mb-4 inline-block">
                {t('craftsmen.notFound')}
              </Kicker>
              <h2
                className="serif m-0 font-normal"
                style={{ fontSize: 48, lineHeight: 1, letterSpacing: '-0.02em' }}
              >
                <em style={{ color: 'var(--accent)' }}>
                  {t('craftsmen.notFound')}
                </em>
              </h2>
            </div>
          ) : viewMode === 'map' ? (
            <CraftsmenMap
              trade={selectedTrade}
              verifiedOnly={verifiedOnly}
              availableOnly={availableOnly}
            />
          ) : (
            <div>
              {filteredAndSorted.map((c, i) => (
                <Reveal key={c.id} delay={(i % 8) * 30}>
                  <ProRow craftsman={c} />
                </Reveal>
              ))}
            </div>
          )}

          {/* Load more — list view only; the map already renders every pin. */}
          {!loading && viewMode !== 'map' && hasMore && (
            <div className="mt-10 flex justify-center">
              <Button
                variant="secondary"
                size="md"
                onClick={handleLoadMore}
                loading={loadingMore}
                disabled={loadingMore}
              >
                {t('craftsmen.loadMore')}
              </Button>
            </div>
          )}

          {/* Result count footer — hidden on map view (map has its own count legend) */}
          {!loading && viewMode !== 'map' && filteredAndSorted.length > 0 && (
            <div className="mt-12 font-mono uppercase text-[11px] tracking-[0.08em] opacity-50 text-center">
              {filteredAndSorted.length}
              {totalCount > filteredAndSorted.length ? ` / ${totalCount}` : ''}{' '}
              {t('craftsmen.craftsmenCount')}
            </div>
          )}
        </div>
      </section>
    </>
  );
}

/**
 * Static, server-renderable header for the craftsmen index. Uses only `t()`
 * (no `useSearchParams`), so it renders into the statically prerendered HTML —
 * giving crawlers, link previews and no-JS users a real <h1> + intro instead of
 * the empty placeholder the interactive content (behind Suspense) leaves behind.
 */
function CraftsmenHeaderStatic({ trade }: { trade?: TradeType }) {
  const { t } = useLanguage();
  // On a trade landing route (/craftsmen/trade/[slug]) the heading names the
  // specific trade so crawlers and users see e.g. "Electricians · Tbilisi".
  const heading = trade ? t(`trades.${TRADE_KEYS[trade]}`) : t('craftsmen.title');
  return (
    <section style={{ paddingTop: 56, paddingBottom: 32 }}>
      <div className="container">
        <Kicker className="mb-4">
          {heading} · {t('footer.location')}
        </Kicker>
        <h1
          className="serif m-0 font-normal"
          style={{
            fontSize: 'clamp(40px, 6vw, 88px)',
            lineHeight: 1.02,
            letterSpacing: '-0.025em',
          }}
        >
          {heading}{' '}
          <em style={{ color: 'var(--accent)' }}>
            {t('footer.location').split(',')[0]}
          </em>
        </h1>
        <p className="text-[15px] opacity-70 m-0 mt-5" style={{ maxWidth: 560 }}>
          {t('craftsmen.subtitle')}
        </p>
      </div>
    </section>
  );
}

export default function CraftsmenPageClient({ trade }: { trade?: TradeType } = {}) {
  return (
    <div style={{ paddingTop: 88, color: 'var(--ink)' }} className="page">
      <Suspense
        fallback={
          <>
            <CraftsmenHeaderStatic trade={trade} />
            <div className="container pb-20">
              <div className="flex flex-col gap-3">
                {[0, 1, 2, 3, 4].map((i) => (
                  <div
                    key={i}
                    className="h-24 rounded-[14px] animate-pulse"
                    style={{ background: 'var(--paper-warm)' }}
                  />
                ))}
              </div>
            </div>
          </>
        }
      >
        <CraftsmenContent lockedTrade={trade} />
      </Suspense>
    </div>
  );
}
