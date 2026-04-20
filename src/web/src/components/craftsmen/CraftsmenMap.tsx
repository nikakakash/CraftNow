'use client';

import { useEffect, useMemo, useState } from 'react';
import Link from 'next/link';
import type { CraftsmanProfile } from '@/lib/types';
import { useLanguage } from '@/lib/i18n';
import { TRADE_LABELS } from '@/lib/constants';

// Known Georgian city centers. Unknown cities default to Tbilisi.
const CITY_CENTERS: Record<string, [number, number]> = {
  'თბილისი': [41.7151, 44.8271],
  'Tbilisi': [41.7151, 44.8271],
  'ბათუმი': [41.6168, 41.6367],
  'Batumi': [41.6168, 41.6367],
  'ქუთაისი': [42.2679, 42.7038],
  'Kutaisi': [42.2679, 42.7038],
  'რუსთავი': [41.5492, 44.9939],
  'Rustavi': [41.5492, 44.9939],
  'ზუგდიდი': [42.5088, 41.8709],
  'Zugdidi': [42.5088, 41.8709],
  'გორი': [41.9847, 44.1086],
  'Gori': [41.9847, 44.1086],
};

// djb2 hash so the same user always lands on the same deterministic pin,
// within a ~3km radius around their city center.
function hashStr(s: string): number {
  let h = 5381;
  for (let i = 0; i < s.length; i++) h = ((h << 5) + h + s.charCodeAt(i)) & 0xffffffff;
  return Math.abs(h);
}

function deterministicOffset(id: string): [number, number] {
  const h = hashStr(id);
  // Split hash into two bytes and scale to ~±0.025 degrees (~2.5km).
  const dx = ((h & 0xffff) / 0xffff - 0.5) * 0.05;
  const dy = (((h >> 16) & 0xffff) / 0xffff - 0.5) * 0.05;
  return [dx, dy];
}

function resolveCoords(c: CraftsmanProfile): [number, number] {
  const center = CITY_CENTERS[c.city] ?? CITY_CENTERS['Tbilisi'];
  const [dx, dy] = deterministicOffset(c.id);
  return [center[0] + dx, center[1] + dy];
}

interface Props {
  craftsmen: CraftsmanProfile[];
}

type LeafletModule = typeof import('leaflet');
type ReactLeafletModule = typeof import('react-leaflet');

type ResolvedLeaflet = {
  L: LeafletModule;
  RL: ReactLeafletModule;
};

export function CraftsmenMap({ craftsmen }: Props) {
  const { t } = useLanguage();
  const [resolved, setResolved] = useState<ResolvedLeaflet | null>(null);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      const [leaflet, reactLeaflet] = await Promise.all([
        import('leaflet'),
        import('react-leaflet'),
        import('leaflet/dist/leaflet.css'),
      ]);
      if (cancelled) return;
      const L = leaflet.default ?? leaflet;
      // Fix default marker icon paths — Next.js doesn't serve the leaflet /images folder.
      type IconDefaultProto = {
        _getIconUrl?: () => string;
      };
      const iconProto = L.Icon.Default.prototype as unknown as IconDefaultProto;
      delete iconProto._getIconUrl;
      L.Icon.Default.mergeOptions({
        iconRetinaUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon-2x.png',
        iconUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon.png',
        shadowUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-shadow.png',
      });
      setResolved({ L, RL: reactLeaflet });
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const markers = useMemo(
    () => craftsmen.map((c) => ({ c, coords: resolveCoords(c) })),
    [craftsmen],
  );

  if (!resolved) {
    return (
      <div className="h-[520px] bg-stone-100 dark:bg-stone-800 rounded-xl flex items-center justify-center">
        <div className="animate-spin rounded-full h-10 w-10 border-t-2 border-amber-500" />
      </div>
    );
  }

  if (markers.length === 0) {
    return (
      <div className="h-[520px] bg-stone-100 dark:bg-stone-800 rounded-xl flex items-center justify-center text-stone-500 dark:text-stone-400">
        {t('admin.noLocation')}
      </div>
    );
  }

  const { MapContainer, TileLayer, Marker, Popup } = resolved.RL;
  const firstCity = CITY_CENTERS[markers[0].c.city] ?? CITY_CENTERS['Tbilisi'];

  return (
    <div className="h-[520px] rounded-xl overflow-hidden border border-[#e8e2d6] dark:border-stone-800 relative z-0">
      <MapContainer
        center={firstCity}
        zoom={12}
        scrollWheelZoom
        style={{ height: '100%', width: '100%' }}
      >
        <TileLayer
          attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />
        {markers.map(({ c, coords }) => (
          <Marker key={c.id} position={coords}>
            <Popup>
              <div className="min-w-[180px]">
                <div className="font-semibold text-stone-900">{c.fullName}</div>
                <div className="text-xs text-stone-600 mb-1">
                  {c.trades.map((tr) => TRADE_LABELS[tr]).join(', ')}
                </div>
                <div className="text-xs text-stone-600 mb-2">
                  ★ {c.averageRating.toFixed(1)} · {c.reviewCount}
                </div>
                <Link
                  href={`/craftsmen/${c.id}`}
                  className="text-xs font-medium text-amber-600 hover:underline"
                >
                  {t('craftsmen.viewProfile') || 'View profile →'}
                </Link>
              </div>
            </Popup>
          </Marker>
        ))}
      </MapContainer>
    </div>
  );
}
