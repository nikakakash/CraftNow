'use client';

import { useState, useEffect, useCallback, Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { useErrorMessage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { TradeType, UserRole, JobRequestDto, BidStatus } from '@/lib/types';
import type { UnlockJobResponse } from '@/lib/types';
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
import { UnlockConfirmModal } from '@/components/credits/UnlockConfirmModal';
import { CreditPurchaseModal } from '@/components/credits/CreditPurchaseModal';
import { Kicker } from '@/components/editorial/Kicker';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { Lock, Coins } from 'lucide-react';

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

  // Credit system state
  const [creditBalance, setCreditBalance] = useState<number>(0);
  const [freeStage, setFreeStage] = useState(false);
  const [unlockModalJob, setUnlockModalJob] = useState<JobRequestDto | null>(null);
  const [showPurchaseModal, setShowPurchaseModal] = useState(false);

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

  // Fetch credit balance for craftsmen
  useEffect(() => {
    if (!isCraftsman) return;
    api.credits.balance().then((b) => {
      setCreditBalance(b.balance);
      setFreeStage(!!b.freeStage);
    }).catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });
  }, [isCraftsman]);

  const handleLoadMore = () => {
    const next = page + 1;
    setPage(next);
    fetchJobs(next);
  };

  const handleAcceptBid = async (jobId: string, bidId: string) => {
    try {
      await api.jobs.acceptBid(jobId, bidId);
      setPage(1);
      await fetchJobs(1);
    } catch {
      // silently handle
    }
  };

  const handleBidSuccess = () => {
    setPage(1);
    fetchJobs(1);
    setSelectedJobId(null);
  };

  const handleCardClick = (job: JobRequestDto) => {
    // If job is locked and viewer is a craftsman, open unlock modal
    if (job.isUnlocked === false && isCraftsman) {
      setUnlockModalJob(job);
      return;
    }
    // Otherwise toggle expand
    setSelectedJobId((prev) => (prev === job.id ? null : job.id));
  };

  const handleUnlocked = (response: UnlockJobResponse) => {
    // Replace the job in the list with the full unlocked version
    if (response.job) {
      setJobs((prev) => prev.map((j) => (j.id === response.job!.id ? response.job! : j)));
      setSelectedJobId(response.job.id);
    }
    setCreditBalance(response.remainingBalance);
    setUnlockModalJob(null);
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
            {/* Credit balance chip for craftsmen (hidden during free stage) */}
            {isCraftsman && !freeStage && (
              <button
                onClick={() => setShowPurchaseModal(true)}
                className="flex items-center gap-1.5 rounded-full px-3.5 py-2 text-[13px] font-medium cursor-pointer transition-colors hover:bg-[var(--accent-soft)]"
                style={{
                  border: '1px solid var(--accent)',
                  color: 'var(--accent)',
                  background: 'transparent',
                }}
                title={t('credits.buy')}
              >
                <Coins className="w-3.5 h-3.5" />
                <span>{creditBalance}</span>
              </button>
            )}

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
            <div className="grid sm:grid-cols-2 gap-3.5">
              {sortedJobs.map((job) => (
                <div key={job.id} className="flex flex-col gap-3">
                  {/* ── Editorial Job Card ── */}
                  <EditorialJobCard
                    job={job}
                    isCraftsman={!!isCraftsman}
                    isExpanded={selectedJobId === job.id}
                    isLocked={job.isUnlocked === false}
                    onClick={() => handleCardClick(job)}
                  />

                  {/* Expanded detail — only for unlocked jobs */}
                  {selectedJobId === job.id && selectedJob && selectedJob.isUnlocked !== false && (
                    <GlassCard className="p-6 animate-fade-in" hover={false}>
                      <p className="text-sm mb-4 whitespace-pre-wrap" style={{ color: 'var(--ink)', opacity: 0.75 }}>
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
                          <span>{selectedJob.customerName}</span>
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

                      {/* Contact & Address */}
                      {(selectedJob.contactPhone || selectedJob.address) && (
                        <div className="flex flex-col gap-2 mb-6">
                          {selectedJob.contactPhone && (
                            <p className="text-sm flex items-center gap-1.5" style={{ opacity: 0.75 }}>
                              <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72c.127.96.361 1.903.7 2.81a2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45c.907.339 1.85.573 2.81.7A2 2 0 0 1 22 16.92z"/></svg>
                              {selectedJob.contactPhone}
                            </p>
                          )}
                          {selectedJob.address && (
                            <div className="flex flex-col gap-2">
                              <p className="text-sm flex items-center gap-1.5" style={{ opacity: 0.75 }}>
                                <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/><circle cx="12" cy="10" r="3"/></svg>
                                {selectedJob.address}
                              </p>
                              <AddressMap address={selectedJob.address} />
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
                                onAccept={
                                  bid.status === BidStatus.Pending
                                    ? (bidId) => handleAcceptBid(selectedJob.id, bidId)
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

                      {/* Not logged in prompt */}
                      {!user && (
                        <div className="text-center py-4">
                          <p className="text-sm mb-3" style={{ opacity: 0.55 }}>
                            {t('jobs.loginForBids')}
                          </p>
                          <Link href="/auth/login">
                            <Button variant="secondary" size="sm">
                              {t('nav.login')}
                            </Button>
                          </Link>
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

      {/* Unlock confirm modal */}
      {unlockModalJob && (
        <UnlockConfirmModal
          isOpen={!!unlockModalJob}
          onClose={() => setUnlockModalJob(null)}
          job={unlockModalJob}
          currentBalance={creditBalance}
          onUnlocked={handleUnlocked}
          onBuyCredits={() => {
            setUnlockModalJob(null);
            setShowPurchaseModal(true);
          }}
        />
      )}

      {/* Credit purchase modal */}
      <CreditPurchaseModal
        isOpen={showPurchaseModal}
        onClose={() => setShowPurchaseModal(false)}
      />
    </div>
  );
}

/* ─────────────────────────────────────────────────────────────────────────────
 * Editorial Job Card — matches cn/Jobs.jsx `JobCard` with hover effects:
 * title scales up, goes italic + accent on hover; dashed bottom border;
 * trade icon in accent-soft square; "BID NOW →" reveal for craftsmen.
 * ───────────────────────────────────────────────────────────────────────────── */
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
  const creditCost = job.creditsToUnlock ?? 0;

  return (
    <article
      onClick={onClick}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      className="cursor-pointer transition-all duration-300 rounded-2xl overflow-hidden"
      style={{
        padding: '24px 28px 22px',
        border: `1px solid var(--line-soft)`,
        background: hover ? 'var(--paper-warm)' : 'transparent',
        transform: hover ? 'translateY(-1px)' : 'translateY(0)',
      }}
    >
      {/* Top row: trade + status + lock badge + time */}
      <div className="flex items-start justify-between mb-4">
        <div className="flex items-center gap-3">
          <div
            className="w-9 h-9 rounded-[10px] flex items-center justify-center shrink-0"
            style={{ background: 'var(--accent-soft)', color: 'var(--accent)' }}
          >
            <TradeIcon trade={job.tradeType} size="sm" />
          </div>
          <div>
            <div className="flex items-center gap-2 mb-0.5">
              <span className="text-sm font-medium" style={{ color: 'var(--accent)' }}>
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
            </div>
            {job.subCategory && (
              <div className="text-[11px]" style={{ opacity: 0.55 }}>
                {job.subCategory}
              </div>
            )}
          </div>
        </div>
        <span className="font-mono text-[10px] tracking-[0.06em] opacity-55 whitespace-nowrap shrink-0">
          {timeAgo(job.createdAt, locale)}
        </span>
      </div>

      {/* Title — editorial scale with hover effect */}
      <h3
        className="serif font-normal mb-4 transition-all duration-300"
        style={{
          fontSize: hover ? 28 : 24,
          lineHeight: 1.15,
          letterSpacing: '-0.02em',
          fontStyle: hover ? 'italic' : 'normal',
          color: hover ? 'var(--accent)' : 'var(--ink)',
          textWrap: 'balance' as never,
        }}
      >
        {job.description}
      </h3>

      {/* Bottom row: budget + bids + district */}
      <div
        className="flex items-end justify-between pt-4"
        style={{ borderTop: '1px dashed var(--line-soft)' }}
      >
        <div>
          {hasBudget ? (
            <div className="serif" style={{ fontSize: 26, lineHeight: 1, letterSpacing: '-0.02em' }}>
              {formatGEL(job.budget!)}
              <span className="font-mono text-[9px] tracking-[0.08em] opacity-50 ml-2 uppercase">
                {t('jobs.budgetLabel')}
              </span>
            </div>
          ) : (
            <div className="text-xs italic" style={{ opacity: 0.55 }}>
              {t('jobs.noBudget')}
            </div>
          )}
          {job.address && (
            <div className="font-mono text-[10px] tracking-[0.06em] opacity-60 uppercase mt-1.5">
              {job.address}
            </div>
          )}
          {job.distanceKm != null && (
            <div className="text-xs font-medium mt-1" style={{ color: '#2FB673' }}>
              {job.distanceKm.toFixed(1)} {t('jobs.kmAway')}
            </div>
          )}
        </div>

        <div className="text-right">
          <div
            className="text-[13px] mb-1"
            style={{
              color: hasBids ? 'var(--accent)' : 'var(--muted)',
              fontWeight: hasBids ? 600 : 400,
            }}
          >
            {job.bidCount} {job.bidCount === 1 ? t('jobs.bidCount') : t('jobs.bidsCount')}
          </div>
          {isCraftsman && (
            <div
              className="font-mono text-[11px] tracking-[0.06em] font-semibold transition-all duration-300 flex items-center gap-1 justify-end"
              style={{
                color: 'var(--accent)',
                opacity: hover ? 1 : 0,
                transform: hover ? 'translateX(0)' : 'translateX(-8px)',
              }}
            >
              {isLocked ? (
                <>
                  <Lock className="w-3 h-3" />
                  {t('credits.unlock')} · {creditCost}
                </>
              ) : (
                t('jobs.bidNow')
              )}
            </div>
          )}
        </div>
      </div>
    </article>
  );
}

export default function JobsPageClient() {
  return (
    <Suspense
      fallback={
        <div className="min-h-screen flex items-center justify-center">
          <Spinner size="lg" />
        </div>
      }
    >
      <JobsContent />
    </Suspense>
  );
}
