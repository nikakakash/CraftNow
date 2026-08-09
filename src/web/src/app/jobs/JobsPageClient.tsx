'use client';

import { useState, useEffect, useCallback, Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { useErrorMessage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { TradeType, UserRole, JobRequestDto, BidStatus } from '@/lib/types';
import { TRADE_KEYS, ALL_TRADES } from '@/lib/constants';
import { formatGEL, formatDate, formatDateTime, timeAgo, imageUrl } from '@/lib/utils';
import { AddressMap } from '@/components/ui/AddressMap';
import { TradeFilter } from '@/components/craftsmen/TradeFilter';
import { BidCard } from '@/components/jobs/BidCard';
import { BidForm } from '@/components/jobs/BidForm';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { GlassCard } from '@/components/ui/GlassCard';
import { ImageLightbox } from '@/components/ui/ImageLightbox';
import { Kicker } from '@/components/editorial/Kicker';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { Lock } from 'lucide-react';

function JobsContent() {
  const searchParams = useSearchParams();
  const { user } = useAuth();
  const { t, locale } = useLanguage();

  const errMsg = useErrorMessage();

  const initialTrade = (() => {
    const raw = Number(searchParams.get('trade'));
    return ALL_TRADES.includes(raw as TradeType) ? (raw as TradeType) : null;
  })();

  const [selectedTrade, setSelectedTrade] = useState<TradeType | null>(initialTrade);
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [selectedJobId, setSelectedJobId] = useState<string | null>(null);
  const [sortMode, setSortMode] = useState<'newest' | 'nearest'>('newest');
  const [lightbox, setLightbox] = useState<{ images: string[]; index: number } | null>(null);

  const hasMore = jobs.length < totalCount;
  const isCraftsman = user?.role === UserRole.Craftsman;

  const hasDistances = jobs.some((j) => j.distanceKm != null);

  const sortedJobs = sortMode === 'nearest' && hasDistances
    ? [...jobs].sort((a, b) => {
        if (a.distanceKm == null) return 1;
        if (b.distanceKm == null) return -1;
        return a.distanceKm - b.distanceKm;
      })
    : jobs;

  const fetchJobs = useCallback(async (requestedPage: number) => {
    const isFirstPage = requestedPage === 1;
    if (isFirstPage) setLoading(true); else setLoadingMore(true);
    try {
      const data = await api.jobs.list({
        ...(selectedTrade ? { trade: selectedTrade } : {}),
        page: requestedPage,
      });
      setJobs((prev) => (isFirstPage ? data.items : [...prev, ...data.items]));
      setTotalCount(data.totalCount);
    } catch (err) {
      console.warn('[jobs] fetch failed:', err);
    } finally {
      if (isFirstPage) setLoading(false); else setLoadingMore(false);
    }
  }, [selectedTrade]);

  useEffect(() => {
    setPage(1);
    fetchJobs(1);
  }, [fetchJobs]);

  const handleLoadMore = () => {
    const next = page + 1;
    setPage(next);
    fetchJobs(next);
  };

  const handleSendOffer = async (jobId: string, bidId: string) => {
    try {
      // Splice the returned job in place. Refetching page 1 also threw away any
      // further pages the user had already loaded and scrolled through.
      const updated = await api.jobs.sendOffer(jobId, bidId);
      setJobs((prev) => prev.map((j) => (j.id === jobId ? updated : j)));
    } catch {
      // silently handle
    }
  };

  const handleBidSuccess = () => {
    setPage(1);
    fetchJobs(1);
    setSelectedJobId(null);
  };

  // Applying is free now — clicking a card just expands its preview.
  const handleCardClick = (job: JobRequestDto) => {
    setSelectedJobId((prev) => (prev === job.id ? null : job.id));
  };

  const selectedJob = jobs.find((j) => j.id === selectedJobId);

  return (
    <div className="min-h-screen" style={{ background: 'var(--paper)' }}>
      {/* ─── Editorial Hero ─── */}
      <section
        className="max-w-[1320px] mx-auto px-7"
        style={{ paddingTop: 48, paddingBottom: 40, borderBottom: '1px solid var(--line-soft)' }}
      >
        <Kicker className="mb-5">
          {isCraftsman ? t('jobs.heroKickerCraftsman') : t('jobs.heroKickerCustomer')}
        </Kicker>
        <div className="grid grid-cols-1 lg:grid-cols-[1fr_auto] gap-10 lg:gap-[60px] items-end">
          <div>
            <h1
              className="serif font-normal m-0"
              style={{
                fontSize: 'clamp(40px, 6vw, 96px)',
                lineHeight: 0.95,
                letterSpacing: '-0.035em',
              }}
            >
              {t('jobs.heroTitle')}{' '}
              <em className="italic" style={{ color: 'var(--accent)' }}>
                {t('jobs.heroTitleEm')}
              </em>
            </h1>
            <p
              className="mt-6 max-w-[580px]"
              style={{ fontSize: 16, opacity: 0.72, lineHeight: 1.55 }}
            >
              {isCraftsman ? t('jobs.heroSubtitleCraftsman') : t('jobs.heroSubtitleCustomer')}
            </p>
          </div>

          {/* Side stats + post button */}
          <div className="flex items-end gap-10">
            <div>
              <div
                className="serif"
                style={{ fontSize: 56, lineHeight: 0.95, letterSpacing: '-0.035em' }}
              >
                {totalCount || '—'}
              </div>
              <div className="font-mono text-[10px] tracking-[0.08em] uppercase opacity-55 mt-1">
                {t('jobs.openJobs')}
              </div>
            </div>
            <div>
              <div
                className="serif"
                style={{ fontSize: 56, lineHeight: 0.95, letterSpacing: '-0.035em' }}
              >
                14&prime;
              </div>
              <div className="font-mono text-[10px] tracking-[0.08em] uppercase opacity-55 mt-1">
                {t('jobs.avgResponse')}
              </div>
            </div>
            {user && user.role === UserRole.Customer && (
              <Link href="/jobs/new">
                <Button variant="primary" size="md">
                  + {t('jobs.postJob')}
                </Button>
              </Link>
            )}
          </div>
        </div>
      </section>

      {/* ─── Sticky Filter Rail ─── */}
      <section
        className="sticky top-16 z-10 max-w-[1320px] mx-auto px-7"
        style={{
          paddingTop: 24,
          paddingBottom: 24,
          borderBottom: '1px solid var(--line-soft)',
          background: 'var(--paper)',
        }}
      >
        <div className="flex items-center gap-6 flex-wrap">
          <div className="flex-1 min-w-0">
            <TradeFilter selected={selectedTrade} onSelect={setSelectedTrade} />
          </div>
          <div className="flex items-center gap-4 shrink-0">
            <div className="flex items-center gap-2.5">
              <span className="font-mono text-[10px] tracking-[0.08em] uppercase opacity-55">
                {t('jobs.sortBy')}
              </span>
              <select
                value={sortMode}
                onChange={(e) => setSortMode(e.target.value as 'newest' | 'nearest')}
                className="rounded-full px-3.5 py-2 text-[13px] cursor-pointer"
                style={{
                  border: '1px solid var(--line-soft)',
                  background: 'transparent',
                  color: 'inherit',
                  fontFamily: 'inherit',
                }}
                title={hasDistances ? undefined : t('jobs.sortNearestHint')}
              >
                <option value="newest">{t('jobs.sortNewest')}</option>
                <option value="nearest" disabled={!hasDistances}>
                  {t('jobs.sortNearest')}
                </option>
              </select>
            </div>
          </div>
        </div>
      </section>

      {/* ─── Jobs Grid ─── */}
      <section className="max-w-[1320px] mx-auto px-7 py-8 pb-14">
        {loading ? (
          <div className="flex justify-center py-20">
            <Spinner size="lg" />
          </div>
        ) : jobs.length === 0 ? (
          /* Editorial empty state */
          <div className="py-20 text-center" style={{ opacity: 0.55 }}>
            <div
              className="serif italic mb-3"
              style={{ fontSize: 48 }}
            >
              {t('jobs.emptyTitle')}
            </div>
            <p style={{ fontSize: 14 }}>{t('jobs.emptyHint')}</p>
          </div>
        ) : (
          <div className="flex flex-col gap-8">
            <div className="flex flex-col gap-3">
              {sortedJobs.map((job) => (
                <div key={job.id} className="flex flex-col gap-3">
                  {/* ── Editorial Job Card ── */}
                  <EditorialJobCard
                    job={job}
                    isCraftsman={!!isCraftsman}
                    isExpanded={selectedJobId === job.id}
                    isLocked={false}
                    onClick={() => handleCardClick(job)}
                  />

                  {/* Expanded preview — budget, photos, description (contact stays hidden until a deal) */}
                  {selectedJobId === job.id && selectedJob && (
                    <GlassCard className="p-6 animate-fade-in" hover={false}>
                      <p className="text-sm mb-4 whitespace-pre-wrap ugc-text" style={{ color: 'var(--ink)', opacity: 0.75 }}>
                        {selectedJob.description}
                      </p>

                      {/* Meta info */}
                      <div className="flex flex-wrap gap-4 mb-6 text-sm">
                        {selectedJob.budget && (
                          <div className="flex items-center gap-2">
                            <span style={{ opacity: 0.5 }}>{t('jobs.budget')}</span>
                            <span className="font-semibold" style={{ color: 'var(--accent)' }}>
                              {formatGEL(selectedJob.budget)}
                            </span>
                          </div>
                        )}
                        <div className="flex items-center gap-2">
                          <span style={{ opacity: 0.5 }}>{t('jobs.postedBy')}</span>
                          <span className="ugc-text">{selectedJob.customerName}</span>
                        </div>
                        {selectedJob.preferredDate && (
                          <div className="flex items-center gap-2">
                            <span style={{ opacity: 0.5 }}>
                              <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
                            </span>
                            <span>{formatDateTime(selectedJob.preferredDate)}</span>
                          </div>
                        )}
                      </div>

                      {/* Contact & Address — phone only after the deal is sealed (isUnlocked). */}
                      {(selectedJob.contactPhone || selectedJob.address) && (
                        <div className="flex flex-col gap-2 mb-6">
                          {selectedJob.isUnlocked && selectedJob.contactPhone && (
                            <p className="text-sm flex items-center gap-1.5" style={{ opacity: 0.75 }}>
                              <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72c.127.96.361 1.903.7 2.81a2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45c.907.339 1.85.573 2.81.7A2 2 0 0 1 22 16.92z"/></svg>
                              {selectedJob.contactPhone}
                            </p>
                          )}
                          {selectedJob.address && (
                            <div className="flex flex-col gap-2">
                              <p className="text-sm flex items-start gap-1.5 min-w-0" style={{ opacity: 0.75 }}>
                                <svg className="shrink-0 mt-0.5" xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/><circle cx="12" cy="10" r="3"/></svg>
                                <span className="ugc-text">{selectedJob.address}</span>
                              </p>
                              {/* Precise map only after the deal — pre-deal we show the district text only. */}
                              {selectedJob.isUnlocked && <AddressMap address={selectedJob.address} />}
                            </div>
                          )}
                        </div>
                      )}

                      {/* Photos */}
                      {selectedJob.imageUrls && selectedJob.imageUrls.length > 0 && (
                        <div className="mb-6">
                          <Kicker className="mb-2">{t('common.photos')}</Kicker>
                          <div className="flex flex-wrap gap-2">
                            {selectedJob.imageUrls.map((url, i) => (
                              <img
                                key={i}
                                src={imageUrl(url)}
                                alt={`job-photo-${i}`}
                                className="w-24 h-24 object-cover rounded-lg cursor-pointer transition-all duration-200 hover:opacity-80"
                                style={{ border: '1px solid var(--line-soft)' }}
                                onClick={() => setLightbox({
                                  images: selectedJob.imageUrls!.map(u => imageUrl(u)),
                                  index: i,
                                })}
                              />
                            ))}
                          </div>
                        </div>
                      )}

                      {/* Bids section */}
                      {selectedJob.bids.length > 0 && (
                        <div className="mb-6">
                          <h3 className="font-semibold text-sm mb-3">
                            {t('jobs.bidsTitle')} ({selectedJob.bids.length})
                          </h3>
                          <div className="flex flex-col gap-3">
                            {selectedJob.bids.map((bid) => (
                              <BidCard
                                key={bid.id}
                                bid={bid}
                                isJobOwner={!!user && selectedJob.customerId === user.userId}
                                onSendOffer={
                                  bid.status === BidStatus.Pending
                                    ? (bidId) => handleSendOffer(selectedJob.id, bidId)
                                    : undefined
                                }
                              />
                            ))}
                          </div>
                        </div>
                      )}

                      {/* Bid form for craftsmen */}
                      {user && user.role === UserRole.Craftsman && selectedJob.customerId !== user.userId && (
                        <BidForm jobId={selectedJob.id} onSuccess={handleBidSuccess} />
                      )}

                      {/* Not logged in → gate the action (apply) behind login/register,
                          returning here afterwards so they can continue with this job. */}
                      {!user && (
                        <div className="text-center py-4 flex flex-col items-center gap-3">
                          <p className="text-sm" style={{ opacity: 0.55 }}>
                            {t('jobs.loginForBids')}
                          </p>
                          <div className="flex items-center gap-2">
                            <Link href={`/auth/login?role=craftsman&redirect=/jobs`}>
                              <Button variant="secondary" size="sm">
                                {t('nav.login')}
                              </Button>
                            </Link>
                            <Link href={`/auth/register?role=craftsman&redirect=/jobs`}>
                              <Button variant="primary" size="sm">
                                {t('nav.register')}
                              </Button>
                            </Link>
                          </div>
                        </div>
                      )}
                    </GlassCard>
                  )}
                </div>
              ))}
            </div>

            {/* Showing count + Load more */}
            <div
              className="flex flex-col items-center gap-3 pt-7"
              style={{ borderTop: '1px solid var(--line-soft)' }}
            >
              {totalCount > 0 && (
                <span className="font-mono text-[11px] tracking-[0.08em] uppercase opacity-55">
                  {t('jobs.showingCount')
                    .replace('{shown}', String(jobs.length))
                    .replace('{total}', String(totalCount))}
                </span>
              )}
              {hasMore && (
                <Button
                  variant="secondary"
                  size="md"
                  onClick={handleLoadMore}
                  loading={loadingMore}
                  disabled={loadingMore}
                >
                  {t('jobs.loadMore')}
                </Button>
              )}
            </div>
          </div>
        )}
      </section>

      {/* Photo lightbox */}
      {lightbox && (
        <ImageLightbox
          images={lightbox.images}
          currentIndex={lightbox.index}
          onClose={() => setLightbox(null)}
          onNavigate={(i) => setLightbox((prev) => prev ? { ...prev, index: i } : null)}
        />
      )}
    </div>
  );
}

/* ─────────────────────────────────────────────────────────────────────────────
 * Editorial Job Row — full-width 3-column layout from cn/Jobs.jsx:
 * [photo panel | main content | budget rail]
 * Photo has trade-tinted placeholder when no images; title goes italic +
 * accent on hover; right rail shows budget + bids + bid CTA.
 * ───────────────────────────────────────────────────────────────────────────── */

const TRADE_TINTS: Record<number, string> = {
  [TradeType.Plumber]: '#B45E3A',
  [TradeType.Electrician]: '#C89838',
  [TradeType.Carpenter]: '#8B5A3C',
  [TradeType.DrainCleaning]: '#4C6B7B',
  [TradeType.Handyman]: '#6B6354',
  [TradeType.HVAC]: '#5B7B8C',
  [TradeType.Finisher]: '#A8553E',
};

function EditorialJobCard({
  job,
  isCraftsman,
  isExpanded,
  isLocked,
  onClick,
}: {
  job: JobRequestDto;
  isCraftsman: boolean;
  isExpanded: boolean;
  isLocked: boolean;
  onClick: () => void;
}) {
  const { t, locale } = useLanguage();
  const [hover, setHover] = useState(false);
  const hasBudget = job.budget != null && job.budget > 0;
  const hasBids = job.bidCount > 0;
  // Only rendered under `isLocked`, which is hardcoded false — jobs are no longer paywalled
  // behind an unlock. Kept so the branch compiles if per-job gating ever comes back.
  const creditCost = job.acceptCost ?? 0;
  const tint = TRADE_TINTS[job.tradeType] ?? '#6B6354';
  const photos = job.imageUrls ?? [];
  const hasPhoto = photos.length > 0;

  return (
    <article
      onClick={onClick}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      className="cursor-pointer transition-all duration-300 rounded-2xl overflow-hidden job-row"
      style={{
        display: 'grid',
        gridTemplateColumns: '180px minmax(0, 1fr) 200px',
        border: '1px solid var(--line-soft)',
        background: hover ? 'var(--paper-warm)' : 'transparent',
      }}
    >
      {/* ── Photo panel ── */}
      <div className="relative overflow-hidden" style={{ background: `${tint}33` }}>
        {hasPhoto ? (
          <img
            src={imageUrl(photos[0])}
            alt={job.description}
            loading="lazy"
            className="absolute inset-0 w-full h-full object-cover transition-transform duration-500"
            style={{ transform: hover ? 'scale(1.05)' : 'scale(1)' }}
            onError={(e) => { (e.target as HTMLImageElement).style.display = 'none'; }}
          />
        ) : (
          <div
            className="absolute inset-0 flex items-center justify-center"
            style={{
              background: `repeating-linear-gradient(135deg, rgba(255,255,255,0.05) 0 2px, transparent 2px 10px), linear-gradient(155deg, ${tint}E6, ${tint}99)`,
              color: 'rgba(255,255,255,0.85)',
            }}
          >
            <TradeIcon trade={job.tradeType} size="lg" />
          </div>
        )}
        {/* Photo count badge */}
        {photos.length > 1 && (
          <div
            className="absolute bottom-2.5 left-2.5 font-mono text-[10px] tracking-[0.06em] flex items-center gap-1.5 px-2.5 py-1 rounded-full"
            style={{
              background: 'rgba(14,14,14,0.7)',
              color: '#fff',
              backdropFilter: 'blur(8px)',
            }}
          >
            <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"><rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="9" cy="9" r="2"/><path d="M21 15l-5-5L5 21"/></svg>
            {photos.length}
          </div>
        )}
      </div>

      {/* ── Main content ── */}
      <div className="flex flex-col justify-center min-w-0" style={{ padding: '22px 28px' }}>
        {/* Trade + status + sub-category + time */}
        <div className="flex items-center gap-2.5 mb-2.5 min-w-0 overflow-hidden">
          <div
            className="w-7 h-7 rounded-lg flex items-center justify-center shrink-0"
            style={{ background: 'var(--accent-soft)', color: 'var(--accent)' }}
          >
            <TradeIcon trade={job.tradeType} size="sm" />
          </div>
          <span className="text-[13px] font-medium" style={{ color: 'var(--accent)' }}>
            {t(`trades.${TRADE_KEYS[job.tradeType]}`)}
          </span>
          <span
            className="font-mono text-[9px] tracking-[0.1em] px-2 py-0.5 rounded"
            style={{ border: '1px solid var(--line-soft)', opacity: 0.7 }}
          >
            {t('jobs.open')}
          </span>
          {isLocked && (
            <span
              className="flex items-center gap-1 font-mono text-[9px] tracking-[0.1em] px-2 py-0.5 rounded"
              style={{ background: 'var(--accent-soft)', color: 'var(--accent)' }}
            >
              <Lock className="w-2.5 h-2.5" />
              {creditCost}
            </span>
          )}
          {job.subCategory && (
            <span className="text-[11px] truncate" style={{ opacity: 0.5 }}>· {job.subCategory}</span>
          )}
          <span className="font-mono text-[10px] tracking-[0.06em] opacity-50 ml-auto whitespace-nowrap">
            {timeAgo(job.createdAt, locale)}
          </span>
        </div>

        {/* Title — editorial hover effect */}
        <h3
          className="serif font-normal m-0 transition-all duration-300 truncate max-w-full job-row-title"
          style={{
            fontSize: hover ? 28 : 25,
            lineHeight: 1.1,
            letterSpacing: '-0.02em',
            fontStyle: hover ? 'italic' : 'normal',
            color: hover ? 'var(--accent)' : 'var(--ink)',
          }}
        >
          {job.description}
        </h3>

        {/* Meta: customer + district */}
        <div className="flex items-center gap-3 mt-2.5 text-xs min-w-0 overflow-hidden" style={{ opacity: 0.6 }}>
          {job.customerName && <span className="shrink-0">{job.customerName}</span>}
          {job.customerName && job.address && <span className="shrink-0" style={{ opacity: 0.4 }}>·</span>}
          {job.address && (
            <span className="font-mono text-[10px] tracking-[0.06em] uppercase truncate">
              📍 {job.address}
            </span>
          )}
          {job.distanceKm != null && (
            <span className="text-xs font-medium shrink-0" style={{ color: '#2FB673' }}>
              {job.distanceKm.toFixed(1)} {t('jobs.kmAway')}
            </span>
          )}
        </div>
      </div>

      {/* ── Right rail: budget + bids + action ── */}
      <div
        className="flex flex-col justify-center items-end gap-3.5 text-right job-row-rail"
        style={{ padding: '22px 28px', borderLeft: '1px dashed var(--line-soft)' }}
      >
        {hasBudget ? (
          <div>
            <div className="serif" style={{ fontSize: 30, lineHeight: 1, letterSpacing: '-0.02em' }}>
              {formatGEL(job.budget!)}
            </div>
            <div className="font-mono text-[9px] tracking-[0.08em] opacity-50 uppercase mt-1">
              {t('jobs.budgetLabel')}
            </div>
          </div>
        ) : (
          <div className="text-xs italic" style={{ opacity: 0.5 }}>
            {t('jobs.noBudget')}
          </div>
        )}

        <div className="flex items-center gap-3">
          <span
            className="text-[13px]"
            style={{
              color: hasBids ? 'var(--accent)' : 'var(--muted)',
              fontWeight: hasBids ? 600 : 400,
            }}
          >
            {job.bidCount} {job.bidCount === 1 ? t('jobs.bidCount') : t('jobs.bidsCount')}
          </span>
          {isCraftsman && (
            <span
              className="font-mono text-[11px] tracking-[0.06em] font-semibold transition-all duration-300"
              style={{
                color: 'var(--accent)',
                opacity: hover ? 1 : 0,
                transform: hover ? 'translateX(0)' : 'translateX(-8px)',
              }}
            >
              {isLocked ? (
                <span className="flex items-center gap-1">
                  <Lock className="w-3 h-3" />
                  {t('credits.unlock')} · {creditCost}
                </span>
              ) : (
                <>{t('jobs.bidNow')} →</>
              )}
            </span>
          )}
        </div>
      </div>

      {/* Responsive override */}
      <style>{`
        @media (max-width: 720px) {
          .job-row { grid-template-columns: 110px minmax(0, 1fr) !important; }
          .job-row-rail {
            grid-column: 1 / -1;
            border-left: none !important;
            border-top: 1px dashed var(--line-soft);
            flex-direction: row !important;
            justify-content: space-between !important;
            align-items: center !important;
          }
        }
      `}</style>
    </article>
  );
}

/**
 * Static, server-renderable hero for the jobs index. Uses only `t()` (no
 * `useSearchParams`, no auth), so it lands in the statically prerendered HTML.
 * Renders the logged-out (customer) copy, which is what crawlers/link previews
 * see; the interactive, role-aware content behind Suspense replaces it on hydration.
 */
function JobsHeroStatic() {
  const { t } = useLanguage();
  return (
    <div className="min-h-screen" style={{ background: 'var(--paper)' }}>
      <section
        className="max-w-[1320px] mx-auto px-7"
        style={{ paddingTop: 48, paddingBottom: 40, borderBottom: '1px solid var(--line-soft)' }}
      >
        <Kicker className="mb-5">{t('jobs.heroKickerCustomer')}</Kicker>
        <h1
          className="serif font-normal m-0"
          style={{ fontSize: 'clamp(40px, 6vw, 96px)', lineHeight: 0.95, letterSpacing: '-0.035em' }}
        >
          {t('jobs.heroTitle')}{' '}
          <em className="italic" style={{ color: 'var(--accent)' }}>
            {t('jobs.heroTitleEm')}
          </em>
        </h1>
        <p className="mt-6 max-w-[580px]" style={{ fontSize: 16, opacity: 0.72, lineHeight: 1.55 }}>
          {t('jobs.heroSubtitleCustomer')}
        </p>
      </section>
      <div className="max-w-[1320px] mx-auto px-7 py-16 flex justify-center">
        <Spinner size="lg" />
      </div>
    </div>
  );
}

export default function JobsPageClient() {
  return (
    <Suspense fallback={<JobsHeroStatic />}>
      <JobsContent />
    </Suspense>
  );
}
