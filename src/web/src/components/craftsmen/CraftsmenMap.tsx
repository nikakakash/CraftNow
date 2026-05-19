'use client';

import { useEffect, useMemo, useRef, useState } from 'react';
import Link from 'next/link';
import { api } from '@/lib/api';
import type { CraftsmanMapPin, TradeType } from '@/lib/types';
import { TRADE_KEYS } from '@/lib/constants';
import { imageUrl } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';

// Default center if the customer declines geolocation. Tbilisi center.
const TBILISI = [41.7151, 44.8271] as [number, number];
const DEFAULT_ZOOM = 12;
const USER_ZOOM = 14;

interface Props {
  trade: TradeType | null;
  verifiedOnly: boolean;
  availableOnly: boolean;
}

type LeafletModule = typeof import('leaflet');
type ReactLeafletModule = typeof import('react-leaflet');

type Resolved = { L: LeafletModule; RL: ReactLeafletModule };

export function CraftsmenMap({ trade, verifiedOnly, availableOnly }: Props) {
  const { t } = useLanguage();
  const [resolved, setResolved] = useState<Resolved | null>(null);
  const [pins, setPins] = useState<CraftsmanMapPin[]>([]);
  const [loading, setLoading] = useState(true);
  const [userCoord, setUserCoord] = useState<[number, number] | null>(null);
  const [locationError, setLocationError] = useState<string | null>(null);
  const mapRef = useRef<LeafletModule extends never ? never : any>(null); // eslint-disable-line @typescript-eslint/no-explicit-any

  // Dynamically import Leaflet so Next.js doesn't try to render its `window`-
  // dependent code server-side. The `leaflet/dist/leaflet.css` side-effect
  // import loads the default styles into the <head>.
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
      // Leaflet's default marker icon expects files under /images/ — Next.js
      // doesn't serve those. Point to the CDN so the default fallback works
      // for anything that doesn't provide a custom divIcon.
      type IconDefaultProto = { _getIconUrl?: () => string };
      const proto = L.Icon.Default.prototype as unknown as IconDefaultProto;
      delete proto._getIconUrl;
      L.Icon.Default.mergeOptions({
        iconRetinaUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon-2x.png',
        iconUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon.png',
        shadowUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-shadow.png',
      });
      setResolved({ L, RL: reactLeaflet });
    })();
    return () => { cancelled = true; };
  }, []);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    api.craftsmen.mapPins({
      trade: trade ?? undefined,
      verifiedOnly,
      availableOnly,
    })
      .then((data) => { if (!cancelled) setPins(data); })
      .catch(() => { if (!cancelled) setPins([]); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [trade, verifiedOnly, availableOnly]);

  const handleUseMyLocation = () => {
    if (!navigator.geolocation) {
      setLocationError(t('map.locationUnavailable'));
      return;
    }
    setLocationError(null);
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        const coord: [number, number] = [pos.coords.latitude, pos.coords.longitude];
        setUserCoord(coord);
        // Fly to the user's location if the map is ready.
        if (mapRef.current && typeof mapRef.current.flyTo === 'function') {
          mapRef.current.flyTo(coord, USER_ZOOM);
        }
      },
      (err) => {
        const msg = err.code === err.PERMISSION_DENIED
          ? t('map.locationDenied')
          : t('map.locationUnavailable');
        setLocationError(msg);
        setTimeout(() => setLocationError(null), 4000);
      },
      { enableHighAccuracy: true, timeout: 10000, maximumAge: 60_000 },
    );
  };

  // Icon factories are memoised because Leaflet allocates DOM for each.
  // `resolved.L` is only defined after the dynamic import resolves.
  const icons = useMemo(() => {
    if (!resolved) return null;
    const { L } = resolved;

    // Static-pin: a muted amber building glyph for "workshop here".
    const staticHtml = `
      <div class="flex items-center justify-center w-8 h-8 rounded-full bg-amber-500 border-2 border-white shadow-md">
        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="white" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><path d="M3 21h18"/><path d="M5 21V7l7-4 7 4v14"/><path d="M10 21v-5h4v5"/></svg>
      </div>`;

    // Live-pin: emerald pulsing dot for "online right now".
    const liveHtml = `
      <div class="relative flex items-center justify-center w-8 h-8">
        <span class="absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-60 animate-ping"></span>
        <span class="relative inline-flex rounded-full h-4 w-4 bg-emerald-500 border-2 border-white shadow-md"></span>
      </div>`;

    const userHtml = `
      <div class="flex items-center justify-center w-4 h-4 rounded-full bg-blue-500 border-2 border-white shadow-md"></div>`;

    return {
      staticIcon: L.divIcon({ html: staticHtml, className: '', iconSize: [32, 32], iconAnchor: [16, 16] }),
      liveIcon: L.divIcon({ html: liveHtml, className: '', iconSize: [32, 32], iconAnchor: [16, 16] }),
      userIcon: L.divIcon({ html: userHtml, className: '', iconSize: [16, 16], iconAnchor: [8, 8] }),
    };
  }, [resolved]);

  if (!resolved || !icons) {
    return (
      <div className="h-[520px] bg-stone-100 dark:bg-stone-800 rounded-xl flex items-center justify-center">
        <div className="animate-spin rounded-full h-10 w-10 border-t-2 border-amber-500" />
      </div>
    );
  }

  const { MapContainer, TileLayer, Marker, Popup } = resolved.RL;

  return (
    <div className="relative h-[520px] rounded-xl overflow-hidden border border-[#e8e2d6] dark:border-stone-800 z-0">
      {/* Use-my-location button overlays the map, top-right. */}
      <button
        type="button"
        onClick={handleUseMyLocation}
        className="absolute top-3 right-3 z-[1000] bg-white dark:bg-stone-800 border border-stone-200 dark:border-stone-700 text-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-xs font-medium shadow hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors"
      >
        {t('map.useMyLocation')}
      </button>

      {locationError && (
        <div className="absolute top-14 right-3 z-[1000] bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 rounded-lg px-3 py-2 text-xs max-w-xs shadow">
          {locationError}
        </div>
      )}

      {/* Empty state overlays the centered map instead of replacing it — users can still pan. */}
      {!loading && pins.length === 0 && (
        <div className="absolute left-1/2 top-1/2 -translate-x-1/2 -translate-y-1/2 z-[500] bg-white dark:bg-stone-800 border border-stone-200 dark:border-stone-700 rounded-lg px-4 py-3 text-sm text-stone-600 dark:text-stone-300 shadow-lg">
          {t('map.noCraftsmenNearby')}
        </div>
      )}

      <MapContainer
        center={userCoord ?? TBILISI}
        zoom={userCoord ? USER_ZOOM : DEFAULT_ZOOM}
        scrollWheelZoom
        style={{ height: '100%', width: '100%' }}
        ref={mapRef}
      >
        <TileLayer
          attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />

        {userCoord && <Marker position={userCoord} icon={icons.userIcon} />}

        {pins.map((pin) => (
          <Marker
            key={pin.id}
            position={[pin.latitude, pin.longitude]}
            icon={pin.pinType === 'live' ? icons.liveIcon : icons.staticIcon}
          >
            <Popup>
              <div className="min-w-[200px]">
                <div className="flex items-center gap-2 mb-2">
                  {pin.profilePhotoUrl && (
                    // D3: imageUrl() enforces the H9 scheme guard (refuses
                    // javascript:/data:/protocol-relative) in case the map
                    // API ever returns a legacy or crafted photo URL.
                    // eslint-disable-next-line @next/next/no-img-element
                    <img
                      src={imageUrl(pin.profilePhotoUrl)}
                      alt=""
                      className="w-10 h-10 rounded-full object-cover border border-stone-200"
                    />
                  )}
                  <div>
                    <div className="font-semibold text-stone-900">
                      {pin.fullName}
                      {pin.isVerified && (
                        <span className="ml-1 text-amber-600" title={t('map.verified')}>✓</span>
                      )}
                    </div>
                    <div className="text-xs text-stone-500">
                      ★ {pin.averageRating.toFixed(1)} · {pin.reviewCount}
                    </div>
                  </div>
                </div>

                <div className="flex flex-wrap gap-1 mb-2">
                  {pin.trades.map((trd) => (
                    <span
                      key={trd}
                      className="text-[10px] bg-stone-100 text-stone-700 px-1.5 py-0.5 rounded-full"
                    >
                      {t(`trades.${TRADE_KEYS[trd]}`)}
                    </span>
                  ))}
                </div>

                <div className="flex items-center justify-between">
                  <span className={`text-[10px] font-medium ${pin.pinType === 'live' ? 'text-emerald-600' : 'text-stone-500'}`}>
                    {pin.pinType === 'live' ? t('map.liveNow') : t('map.atWorkshop')}
                  </span>
                  <Link
                    href={`/craftsmen/${pin.id}`}
                    className="text-xs font-medium text-amber-600 hover:underline"
                  >
                    {t('craftsmen.viewProfile')} →
                  </Link>
                </div>
              </div>
            </Popup>
          </Marker>
        ))}
      </MapContainer>
    </div>
  );
}
