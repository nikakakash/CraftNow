'use client';

import { useState, useEffect, useCallback, Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { TradeType, UserRole, JobRequestDto, BidStatus } from '@/lib/types';
import { formatGEL, formatDate, imageUrl } from '@/lib/utils';
import { AddressMap } from '@/components/ui/AddressMap';
import { TradeFilter } from '@/components/craftsmen/TradeFilter';
import { JobRequestCard } from '@/components/jobs/JobRequestCard';
import { BidCard } from '@/components/jobs/BidCard';
import { BidForm } from '@/components/jobs/BidForm';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { GlassCard } from '@/components/ui/GlassCard';
import { ImageLightbox } from '@/components/ui/ImageLightbox';

function JobsContent() {
  const searchParams = useSearchParams();
  const { user } = useAuth();
  const { t } = useLanguage();

  const initialTrade = searchParams.get('trade')
    ? (Number(searchParams.get('trade')) as TradeType)
    : null;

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

  // "Nearest" is only meaningful when the viewing craftsman has a service
  // location set (the server populates distanceKm only in that case). The
  // backend sends distanceKm: null (not omitted), so we compare with != null.
  const hasDistances = jobs.some((j) => j.distanceKm != null);

  const sortedJobs = sortMode === 'nearest' && hasDistances
    ? [...jobs].sort((a, b) => {
        // Jobs with no distance sink to the bottom so nearest-first doesn't hide them.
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

  // Initial fetch + refetch when trade filter changes
  useEffect(() => {
    setPage(1);
    fetchJobs(1);
  }, [fetchJobs]);

  const handleLoadMore = () => {
    const next = page + 1;
    setPage(next);
    fetchJobs(next);
  };

  const handleAcceptBid = async (jobId: string, bidId: string) => {
    try {
      await api.jobs.acceptBid(jobId, bidId);
      // Reload from page 1 to get fresh state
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

  const selectedJob = jobs.find((j) => j.id === selectedJobId);

  return (
    <div className="min-h-screen py-8 px-4">
      <div className="max-w-6xl mx-auto">
        {/* Header */}
        <div className="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-4 mb-8">
          <div>
            <h1 className="text-3xl font-bold text-stone-900 dark:text-stone-100">
              {t('jobs.title')}
            </h1>
            <p className="text-stone-500 dark:text-stone-400 mt-1">
              {t('jobs.subtitle')}
            </p>
          </div>
          {user && user.role === UserRole.Customer && (
            <Link href="/jobs/new">
              <Button variant="primary" size="md">
                {t('jobs.postJob')}
              </Button>
            </Link>
          )}
        </div>

        {/* Trade filter + sort */}
        <div className="flex flex-wrap items-center gap-3">
          <div className="flex-1 min-w-0">
            <TradeFilter selected={selectedTrade} onSelect={setSelectedTrade} />
          </div>
          <div className="flex items-center gap-2 shrink-0">
            <label className="text-xs text-stone-500 dark:text-stone-400">{t('jobs.sortBy')}:</label>
            <select
              value={sortMode}
              onChange={(e) => setSortMode(e.target.value as 'newest' | 'nearest')}
              className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-2 py-1 text-sm text-stone-900 dark:text-stone-100"
              title={hasDistances ? undefined : t('jobs.sortNearestHint')}
            >
              <option value="newest">{t('jobs.sortNewest')}</option>
              <option value="nearest" disabled={!hasDistances}>{t('jobs.sortNearest')}</option>
            </select>
          </div>
        </div>

        {/* Content */}
        {loading ? (
          <div className="flex justify-center py-20">
            <Spinner size="lg" />
          </div>
        ) : jobs.length === 0 ? (
          <EmptyState
            message={t('jobs.empty')}
            icon={'\uD83D\uDCCB'}
          />
        ) : (
          <div className="flex flex-col gap-8 mt-8">
          <div className="grid md:grid-cols-2 gap-6">
            {sortedJobs.map((job) => (
              <div key={job.id} className="flex flex-col gap-3">
                <JobRequestCard
                  job={job}
                  onClick={() =>
                    setSelectedJobId((prev) => (prev === job.id ? null : job.id))
                  }
                />

                {/* Expanded detail */}
                {selectedJobId === job.id && selectedJob && (
                  <GlassCard className="p-6 animate-fade-in" hover={false}>
                    {/* Full description */}
                    <p className="text-stone-700 dark:text-stone-300 text-sm mb-4 whitespace-pre-wrap">
                      {selectedJob.description}
                    </p>

                    {/* Meta info */}
                    <div className="flex flex-wrap gap-4 mb-6 text-sm">
                      {selectedJob.budget && (
                        <div className="flex items-center gap-2">
                          <span className="text-stone-400 dark:text-stone-500">
                            {t('jobs.budget')}
                          </span>
                          <span className="text-amber-600 dark:text-amber-400 font-semibold">
                            {formatGEL(selectedJob.budget)}
                          </span>
                        </div>
                      )}
                      <div className="flex items-center gap-2">
                        <span className="text-stone-400 dark:text-stone-500">
                          {t('jobs.postedBy')}
                        </span>
                        <span className="text-stone-900 dark:text-stone-100">{selectedJob.customerName}</span>
                      </div>
                      {selectedJob.preferredDate && (
                        <div className="flex items-center gap-2">
                          <span className="text-stone-400 dark:text-stone-500">📅</span>
                          <span className="text-stone-900 dark:text-stone-100">{formatDate(selectedJob.preferredDate)}</span>
                        </div>
                      )}
                    </div>

                    {/* Contact & Address */}
                    {(selectedJob.contactPhone || selectedJob.address) && (
                      <div className="flex flex-col gap-2 mb-6">
                        {selectedJob.contactPhone && (
                          <p className="text-stone-700 dark:text-stone-300 text-sm flex items-center gap-1.5">
                            <span>📱</span> {selectedJob.contactPhone}
                          </p>
                        )}
                        {selectedJob.address && (
                          <div className="flex flex-col gap-2">
                            <p className="text-stone-700 dark:text-stone-300 text-sm flex items-center gap-1.5">
                              <span>📍</span> {selectedJob.address}
                            </p>
                            <AddressMap address={selectedJob.address} />
                          </div>
                        )}
                      </div>
                    )}

                    {/* Photos */}
                    {selectedJob.imageUrls && selectedJob.imageUrls.length > 0 && (
                      <div className="mb-6">
                        <p className="text-stone-500 dark:text-stone-400 text-xs mb-2">{t('common.photos')}:</p>
                        <div className="flex flex-wrap gap-2">
                          {selectedJob.imageUrls.map((url, i) => (
                            <img
                              key={i}
                              src={imageUrl(url)}
                              alt={`job-photo-${i}`}
                              className="w-24 h-24 object-cover rounded-lg border border-stone-300 dark:border-stone-700 hover:border-amber-500/50 transition-colors cursor-pointer"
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
                        <h3 className="text-stone-900 dark:text-stone-100 font-semibold text-sm mb-3">
                          {t('jobs.bidsTitle')} ({selectedJob.bids.length})
                        </h3>
                        <div className="flex flex-col gap-3">
                          {selectedJob.bids.map((bid) => (
                            <BidCard
                              key={bid.id}
                              bid={bid}
                              isJobOwner={
                                !!user && selectedJob.customerId === user.userId
                              }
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
                    {user &&
                      user.role === UserRole.Craftsman &&
                      selectedJob.customerId !== user.userId && (
                        <BidForm
                          jobId={selectedJob.id}
                          onSuccess={handleBidSuccess}
                        />
                      )}

                    {/* Not logged in prompt */}
                    {!user && (
                      <div className="text-center py-4">
                        <p className="text-stone-500 dark:text-stone-400 text-sm mb-3">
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
            <div className="flex flex-col items-center gap-3">
              {totalCount > 0 && (
                <p className="text-stone-400 dark:text-stone-500 text-sm">
                  {t('jobs.showingCount')
                    .replace('{shown}', String(jobs.length))
                    .replace('{total}', String(totalCount))}
                </p>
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
      </div>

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

export default function JobsPage() {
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
