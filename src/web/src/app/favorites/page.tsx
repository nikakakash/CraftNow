'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { CraftsmanProfile } from '@/lib/types';
import { CraftsmanCard } from '@/components/craftsmen/CraftsmanCard';
import { Spinner } from '@/components/ui/Spinner';
import { Button } from '@/components/ui/Button';

export default function FavoritesPage() {
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const { t } = useLanguage();
  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!authLoading && !user) {
      router.push('/auth/login?redirect=/favorites');
    }
  }, [user, authLoading, router]);

  useEffect(() => {
    if (user) {
      api.favorites
        .list()
        .then(setCraftsmen)
        .catch(() => setCraftsmen([]))
        .finally(() => setLoading(false));
    }
  }, [user]);

  if (authLoading) {
    return (
      <div className="min-h-screen page-glow flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (!user) return null;

  return (
    <div className="min-h-screen page-glow py-8 px-4 max-w-6xl mx-auto">
      <h1 className="text-3xl font-bold mb-2 gradient-text animate-fade-in">
        {t('favorites.title')}
      </h1>
      <p className="text-slate-400 mb-8 animate-fade-in stagger-1">
        {t('favorites.subtitle')}
      </p>

      {loading ? (
        <div className="flex justify-center py-20">
          <Spinner size="lg" />
        </div>
      ) : craftsmen.length === 0 ? (
        <div className="flex flex-col items-center justify-center py-20 gap-4">
          <div className="text-6xl opacity-50">
            <svg
              xmlns="http://www.w3.org/2000/svg"
              className="w-16 h-16 text-slate-500"
              fill="none"
              viewBox="0 0 24 24"
              stroke="currentColor"
              strokeWidth={1.5}
            >
              <path
                strokeLinecap="round"
                strokeLinejoin="round"
                d="M21 8.25c0-2.485-2.099-4.5-4.688-4.5-1.935 0-3.597 1.126-4.312 2.733-.715-1.607-2.377-2.733-4.313-2.733C5.1 3.75 3 5.765 3 8.25c0 7.22 9 12 9 12s9-4.78 9-12z"
              />
            </svg>
          </div>
          <p className="text-slate-400 text-lg">
            {t('favorites.empty')}
          </p>
          <Link href="/craftsmen">
            <Button variant="secondary" size="md">
              {t('favorites.viewCraftsmen')}
            </Button>
          </Link>
        </div>
      ) : (
        <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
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
    </div>
  );
}
