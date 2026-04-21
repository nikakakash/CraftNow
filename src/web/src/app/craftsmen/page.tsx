'use client';

import { useState, useEffect, useCallback, useMemo, Suspense } from 'react';
import dynamic from 'next/dynamic';
import { useSearchParams, useRouter } from 'next/navigation';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { TradeFilter } from '@/components/craftsmen/TradeFilter';
import { CraftsmanCard } from '@/components/craftsmen/CraftsmanCard';
import { EmptyState } from '@/components/ui/EmptyState';

const CraftsmenMap = dynamic(
  () => import('@/components/craftsmen/CraftsmenMap').then((m) => m.CraftsmenMap),
  {
    ssr: false,
    loading: () => (
      <div className="h-[520px] bg-stone-100 dark:bg-stone-800 rounded-xl animate-pulse" />
    ),
  },
);

type SortOption = 'rating' | 'name' | 'reviews';
type ViewMode = 'list' | 'map';

function CraftsmenContent() {
  const searchParams = useSearchParams();
  const router = useRouter();
  const { t } = useLanguage();

  const tradeParam = searchParams.get('trade');
  const searchParam = searchParams.get('search') || '';
  const initialTrade = tradeParam ? (Number(tradeParam) as TradeType) : null;

  const [selectedTrade, setSelectedTrade] = useState<TradeType | null>(initialTrade);
  const [searchQuery, setSearchQuery] = useState(searchParam);
  const [debouncedSearch, setDebouncedSearch] = useState(searchParam);
  const [sortBy, setSortBy] = useState<SortOption>('rating');
  const [availableOnly, setAvailableOnly] = useState(false);
  const [verifiedOnly, setVerifiedOnly] = useState(false);
  const [viewMode, setViewMode] = useState<ViewMode>('list');
  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);

  // Debounce search
  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(searchQuery), 300);
    return () => clearTimeout(timer);
  }, [searchQuery]);

  const fetchCraftsmen = useCallback(async (trade: TradeType | null, search: string) => {
    setLoading(true);
    try {
      const params: { trade?: TradeType; search?: string } = {};
      if (trade) params.trade = trade;
      if (search.trim()) params.search = search.trim();
      const data = await api.craftsmen.list(Object.keys(params).length > 0 ? params : undefined);
      setCraftsmen(data.items);
    } catch {
      setCraftsmen([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchCraftsmen(selectedTrade, debouncedSearch);
  }, [selectedTrade, debouncedSearch, fetchCraftsmen]);

  // Sync to URL
  const updateUrl = useCallback((trade: TradeType | null, search: string) => {
    const params = new URLSearchParams();
    if (trade) params.set('trade', String(trade));
    if (search.trim()) params.set('search', search.trim());
    router.replace(`/craftsmen${params.toString() ? `?${params}` : ''}`, { scroll: false });
  }, [router]);

  const handleTradeSelect = (trade: TradeType | null) => {
    setSelectedTrade(trade);
    updateUrl(trade, debouncedSearch);
  };

  const handleSearchChange = (value: string) => {
    setSearchQuery(value);
  };

  // Update URL when debounced search changes
  useEffect(() => {
    updateUrl(selectedTrade, debouncedSearch);
  }, [debouncedSearch, selectedTrade, updateUrl]);

  // Client-side filter + sort
  const filteredAndSorted = useMemo(() => {
    let result = [...craftsmen];

    // Availability filter
    if (availableOnly) {
      result = result.filter(c => c.isAvailable);
    }

    // Verification filter — client-side on list view; the map endpoint accepts it server-side.
    if (verifiedOnly) {
      result = result.filter(c => c.isVerified);
    }

    // Sort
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

  return (
    <>
      {/* Search + Sort row */}
      <div className="flex flex-col sm:flex-row gap-3 mb-6">
        <div className="relative flex-1">
          <span className="absolute left-3.5 top-1/2 -translate-y-1/2 text-stone-400 dark:text-stone-500">🔍</span>
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => handleSearchChange(e.target.value)}
            placeholder={t('craftsmen.searchPlaceholder')}
            className="w-full pl-10 pr-4 py-3 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all duration-300"
          />
          {searchQuery && (
            <button
              onClick={() => setSearchQuery('')}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-stone-400 dark:text-stone-500 hover:text-stone-900 dark:hover:text-stone-100 transition-colors"
            >
              ✕
            </button>
          )}
        </div>
        <select
          value={sortBy}
          onChange={(e) => setSortBy(e.target.value as SortOption)}
          className="px-4 py-3 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all duration-300 cursor-pointer sm:w-48"
        >
          <option value="rating">{t('craftsmen.sortByRating')}</option>
          <option value="name">{t('craftsmen.sortByName')}</option>
          <option value="reviews">{t('craftsmen.sortByReviews')}</option>
        </select>
      </div>

      {/* Trade filter */}
      <TradeFilter selected={selectedTrade} onSelect={handleTradeSelect} />

      {/* Filter chips + view toggle + result count */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 mt-4 mb-6">
        <div className="flex items-center gap-4">
          <label className="flex items-center gap-2 cursor-pointer group">
            <input
              type="checkbox"
              checked={availableOnly}
              onChange={(e) => setAvailableOnly(e.target.checked)}
              className="w-4 h-4 rounded border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-amber-500 focus:ring-amber-500/50 focus:ring-offset-0 cursor-pointer"
            />
            <span className="text-sm text-stone-500 dark:text-stone-400 group-hover:text-stone-900 dark:group-hover:text-stone-100 transition-colors">
              {t('craftsmen.availableOnly')}
            </span>
          </label>

          <label className="flex items-center gap-2 cursor-pointer group">
            <input
              type="checkbox"
              checked={verifiedOnly}
              onChange={(e) => setVerifiedOnly(e.target.checked)}
              className="w-4 h-4 rounded border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-amber-500 focus:ring-amber-500/50 focus:ring-offset-0 cursor-pointer"
            />
            <span className="text-sm text-stone-500 dark:text-stone-400 group-hover:text-stone-900 dark:group-hover:text-stone-100 transition-colors">
              {t('craftsmen.verifiedOnly')}
            </span>
          </label>
        </div>

        <div className="flex items-center gap-3">
          <div
            role="tablist"
            aria-label="view mode"
            className="inline-flex rounded-xl overflow-hidden border border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800"
          >
            <button
              role="tab"
              aria-selected={viewMode === 'list'}
              onClick={() => setViewMode('list')}
              className={`px-3 py-1.5 text-sm font-medium transition-colors ${
                viewMode === 'list'
                  ? 'bg-amber-500 text-white'
                  : 'text-stone-700 dark:text-stone-300 hover:bg-stone-50 dark:hover:bg-stone-800/60'
              }`}
            >
              {t('craftsmen.listView')}
            </button>
            <button
              role="tab"
              aria-selected={viewMode === 'map'}
              onClick={() => setViewMode('map')}
              className={`px-3 py-1.5 text-sm font-medium transition-colors ${
                viewMode === 'map'
                  ? 'bg-amber-500 text-white'
                  : 'text-stone-700 dark:text-stone-300 hover:bg-stone-50 dark:hover:bg-stone-800/60'
              }`}
            >
              {t('craftsmen.mapView')}
            </button>
          </div>

          {!loading && (
            <span className="text-sm text-stone-400 dark:text-stone-500">
              {t('craftsmen.found')} {filteredAndSorted.length} {t('craftsmen.craftsmenCount')}
            </span>
          )}
        </div>
      </div>

      {/* Results */}
      {loading ? (
        <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
          {[1, 2, 3, 4, 5, 6].map((i) => (
            <div key={i} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] h-48 animate-pulse" />
          ))}
        </div>
      ) : filteredAndSorted.length === 0 ? (
        <div className="mt-8">
          <EmptyState
            icon="🔍"
            message={t('craftsmen.notFound')}
          />
        </div>
      ) : viewMode === 'map' ? (
        <CraftsmenMap
          trade={selectedTrade}
          verifiedOnly={verifiedOnly}
          availableOnly={availableOnly}
        />
      ) : (
        <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
          {filteredAndSorted.map((c) => (
            <div
              key={c.id}
              className="animate-slide-up"
            >
              <CraftsmanCard craftsman={c} />
            </div>
          ))}
        </div>
      )}
    </>
  );
}

export default function CraftsmenPage() {
  const { t } = useLanguage();

  return (
    <div className="min-h-screen py-8 px-4 max-w-6xl mx-auto">
      <h1 className="text-3xl font-bold mb-2 animate-fade-in">
        {t('craftsmen.title')}
      </h1>
      <p className="text-stone-500 dark:text-stone-400 mb-8 animate-fade-in">
        {t('craftsmen.subtitle')}
      </p>

      <Suspense
        fallback={
          <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6 mt-8">
            {[1, 2, 3].map((i) => (
              <div key={i} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] h-48 animate-pulse" />
            ))}
          </div>
        }
      >
        <CraftsmenContent />
      </Suspense>
    </div>
  );
}
