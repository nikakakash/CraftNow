'use client';

import { useState, useEffect, useCallback, Suspense } from 'react';
import { useSearchParams, useRouter } from 'next/navigation';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { api } from '@/lib/api';
import { TradeFilter } from '@/components/craftsmen/TradeFilter';
import { CraftsmanCard } from '@/components/craftsmen/CraftsmanCard';
import { EmptyState } from '@/components/ui/EmptyState';

function CraftsmenContent() {
  const searchParams = useSearchParams();
  const router = useRouter();

  const tradeParam = searchParams.get('trade');
  const initialTrade = tradeParam ? (Number(tradeParam) as TradeType) : null;

  const [selectedTrade, setSelectedTrade] = useState<TradeType | null>(initialTrade);
  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchCraftsmen = useCallback(async (trade: TradeType | null) => {
    setLoading(true);
    try {
      const data = await api.craftsmen.list(trade ? { trade } : undefined);
      setCraftsmen(data.items);
    } catch {
      setCraftsmen([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchCraftsmen(selectedTrade);
  }, [selectedTrade, fetchCraftsmen]);

  const handleTradeSelect = (trade: TradeType | null) => {
    setSelectedTrade(trade);
    const params = new URLSearchParams();
    if (trade) params.set('trade', String(trade));
    router.replace(`/craftsmen${params.toString() ? `?${params}` : ''}`, { scroll: false });
  };

  return (
    <>
      <TradeFilter selected={selectedTrade} onSelect={handleTradeSelect} />

      {loading ? (
        <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6 mt-8">
          {[1, 2, 3, 4, 5, 6].map((i) => (
            <div
              key={i}
              className="glass rounded-2xl h-48 animate-pulse"
            />
          ))}
        </div>
      ) : craftsmen.length === 0 ? (
        <div className="mt-12">
          <EmptyState
            icon={'\u{1F50D}'}
            message={'\u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10D5\u10D4\u10E0 \u10DB\u10DD\u10D8\u10EB\u10D4\u10D1\u10DC\u10D0'}
          />
        </div>
      ) : (
        <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6 mt-8">
          {craftsmen.map((c, i) => (
            <div
              key={c.id}
              className={`animate-slide-up stagger-${Math.min(i % 3 + 1, 4)}`}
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
  return (
    <div className="min-h-screen page-glow py-8 px-4 max-w-6xl mx-auto">
      <h1 className="text-3xl font-bold mb-2 animate-fade-in">
        {'\u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D4\u10D1\u10D8'}
      </h1>
      <p className="text-slate-400 mb-8 animate-fade-in stagger-1">
        {'\u10D8\u10DE\u10DD\u10D5\u10D4 \u10E1\u10D0\u10E3\u10D9\u10D4\u10D7\u10D4\u10E1\u10DD \u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10E8\u10D8'}
      </p>

      <Suspense
        fallback={
          <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6 mt-8">
            {[1, 2, 3].map((i) => (
              <div key={i} className="glass rounded-2xl h-48 animate-pulse" />
            ))}
          </div>
        }
      >
        <CraftsmenContent />
      </Suspense>
    </div>
  );
}
