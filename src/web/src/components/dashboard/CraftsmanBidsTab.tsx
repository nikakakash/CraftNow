'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { BidStatus } from '@/lib/types';
import type { JobRequestDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { Chip } from '@/components/editorial/Chip';
import { CreditPurchaseModal } from '@/components/credits/CreditPurchaseModal';
import { JobRequestRow } from './JobRequestRow';

type SortMode = 'newest' | 'oldest' | 'date';
type FilterStatus = BidStatus | 'all';

const PAGE_SIZE = 20;

interface CraftsmanBidsTabProps {
  highlightId?: string | null;
}

export function CraftsmanBidsTab({ highlightId }: CraftsmanBidsTabProps = {}) {
  const { user } = useAuth();
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [filter, setFilter] = useState<FilterStatus>('all');
  const [sort, setSort] = useState<SortMode>('newest');
  const [balance, setBalance] = useState(0);
  const [error, setError] = useState('');
  const [showPurchase, setShowPurchase] = useState(false);

  // Only the balance is global. The cost of accepting is per-job (`job.acceptCost`,
  // value-scaled by the client's budget) and comes down with the job itself.
  useEffect(() => {
    api.credits.balance().then((b) => setBalance(b.balance)).catch(() => {});
  }, []);

  const refreshBalance = useCallback(() => {
    api.credits.balance().then((b) => setBalance(b.balance)).catch(() => {});
  }, []);

  const fetchJobs = useCallback(async (requestedPage: number) => {
    const isFirst = requestedPage === 1;
    if (isFirst) setLoading(true); else setLoadingMore(true);
    try {
      const data = await api.jobs.my({ page: requestedPage, pageSize: PAGE_SIZE });
      const myBids = data.items.filter((j) => j.bids.some((b) => b.craftsmanId === user?.userId));
      setJobs((prev) => isFirst ? myBids : [...prev, ...myBids]);
      setTotalCount(data.totalCount);
      setPage(requestedPage);
    } catch { /* silently handle */ }
    finally {
      if (isFirst) setLoading(false); else setLoadingMore(false);
    }
  }, [user?.userId]);

  useEffect(() => { fetchJobs(1); }, [fetchJobs]);

  // Scroll + highlight the matching row once data has loaded.
  useEffect(() => {
    if (loading || !highlightId) return;
    const target = document.getElementById(`job-${highlightId}`);
    if (!target) return;
    const id = window.setTimeout(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 60);
    return () => window.clearTimeout(id);
  }, [loading, highlightId, jobs.length]);

  // Helper: get the craftsman's own bid on a job
  const getMyBid = useCallback(
    (job: JobRequestDto) => job.bids.find((b) => b.craftsmanId === user?.userId),
    [user?.userId],
  );

  const respondOffer = useCallback(async (jobId: string, bidId: string, accept: boolean) => {
    setError('');
    // Accepting an offer charges coins. Pre-check against THIS job's cost — the server
    // scales it by the client's budget, so a global flat cost would both mislabel the
    // price and refuse accepts the craftsman could actually afford.
    const cost = jobs.find((j) => j.id === jobId)?.acceptCost ?? 0;
    if (accept && balance < cost) {
      setShowPurchase(true);
      return;
    }
    try {
      // The endpoint returns the updated job, so splice it in rather than refetching
      // the whole first page — one round-trip instead of two, and the row updates in
      // place without the list flashing.
      const updated = await api.jobs.respondToOffer(jobId, bidId, accept);
      setJobs((prev) => prev.map((j) => (j.id === jobId ? updated : j)));
      // Coins were spent on accept — refresh the cached balance.
      if (accept) refreshBalance();
    } catch (e) {
      // Surface stale/expired-offer, network and other errors as an in-app banner.
      setError(errMsg(e));
    }
  }, [jobs, balance, refreshBalance, errMsg]);

  const hasMore = jobs.length < totalCount;

  // Filter + sort (client-side on loaded data)
  const displayed = useMemo(() => {
    let list = jobs;

    if (filter !== 'all') {
      list = list.filter((j) => {
        const myBid = getMyBid(j);
        return myBid && myBid.status === filter;
      });
    }

    if (sort === 'newest') {
      list = [...list].sort((a, b) => {
        const aBid = getMyBid(a);
        const bBid = getMyBid(b);
        return new Date(bBid?.createdAt ?? b.createdAt).getTime() - new Date(aBid?.createdAt ?? a.createdAt).getTime();
      });
    } else if (sort === 'oldest') {
      list = [...list].sort((a, b) => {
        const aBid = getMyBid(a);
        const bBid = getMyBid(b);
        return new Date(aBid?.createdAt ?? a.createdAt).getTime() - new Date(bBid?.createdAt ?? b.createdAt).getTime();
      });
    } else {
      list = [...list].sort((a, b) => {
        const aDate = a.preferredDate ?? a.createdAt;
        const bDate = b.preferredDate ?? b.createdAt;
        return new Date(aDate).getTime() - new Date(bDate).getTime();
      });
    }

    return list;
  }, [jobs, filter, sort, getMyBid]);

  const filterOptions: { key: FilterStatus; label: string }[] = [
    { key: 'all', label: t('dashboard.filterAll') },
    { key: BidStatus.Pending, label: t('statuses.applied') },
    { key: BidStatus.Offered, label: t('statuses.offered') },
    { key: BidStatus.Accepted, label: t('dashboard.filterAccepted') },
    { key: BidStatus.Rejected, label: t('dashboard.filterRejected') },
  ];

  const counts = useMemo(() => {
    const m = new Map<FilterStatus, number>();
    m.set('all', jobs.length);
    for (const j of jobs) {
      const bid = getMyBid(j);
      if (bid) {
        m.set(bid.status, (m.get(bid.status) ?? 0) + 1);
      }
    }
    return m;
  }, [jobs, getMyBid]);

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (jobs.length === 0) {
    return <EmptyState message={t('dashboard.noBids')} icon={'📝'} />;
  }

  return (
    <div className="flex flex-col gap-4">
      {/* Action error banner (e.g. stale/expired offer) — dismissible */}
      {error && (
        <div
          role="alert"
          className="flex items-start justify-between gap-3 p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm"
        >
          <span>{error}</span>
          <button
            type="button"
            onClick={() => setError('')}
            aria-label="Dismiss"
            className="shrink-0 leading-none opacity-70 hover:opacity-100"
          >
            ×
          </button>
        </div>
      )}

      {/* Filter + Sort bar */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div className="flex flex-wrap items-center gap-1.5">
          {filterOptions.map((opt) => {
            const count = counts.get(opt.key) ?? 0;
            return (
              <Chip
                key={String(opt.key)}
                active={filter === opt.key}
                onClick={() => setFilter(opt.key)}
              >
                {opt.label}
                {count > 0 && (
                  <span
                    className="font-mono text-[10px]"
                    style={{ opacity: filter === opt.key ? 0.8 : 0.45 }}
                  >
                    {count}
                  </span>
                )}
              </Chip>
            );
          })}
        </div>

        <select
          value={sort}
          onChange={(e) => setSort(e.target.value as SortMode)}
          className="text-sm rounded-lg border px-3 py-2 bg-white dark:bg-stone-800 dark:text-stone-200 cursor-pointer"
          style={{ borderColor: 'var(--line-soft)', color: 'var(--ink)' }}
        >
          <option value="newest">{t('dashboard.sortNewest')}</option>
          <option value="oldest">{t('dashboard.sortOldest')}</option>
          <option value="date">{t('dashboard.sortByDate')}</option>
        </select>
      </div>

      {/* Job list */}
      {displayed.length === 0 ? (
        <div className="text-center py-10 text-stone-400 text-sm">
          {t('dashboard.noBids')}
        </div>
      ) : (
        <div className="flex flex-col gap-3">
          {displayed.map((job) => (
            <JobRequestRow
              key={job.id}
              job={job}
              isOwner={false}
              myBid={getMyBid(job)}
              highlighted={highlightId === job.id}
              onRespondOffer={respondOffer}
            />
          ))}
        </div>
      )}

      {/* Load more */}
      {hasMore && (
        <div className="flex justify-center pt-2">
          <button
            onClick={() => fetchJobs(page + 1)}
            disabled={loadingMore}
            className="px-6 py-2.5 rounded-full text-sm font-medium transition-colors"
            style={{
              border: '1.5px solid var(--line-soft)',
              color: 'var(--ink)',
              opacity: loadingMore ? 0.5 : 1,
            }}
          >
            {loadingMore ? <Spinner size="sm" /> : t('jobs.loadMore')}
          </button>
        </div>
      )}

      {/* Coin purchase — opened when the craftsman lacks coins to accept an offer */}
      <CreditPurchaseModal
        isOpen={showPurchase}
        onClose={() => { setShowPurchase(false); refreshBalance(); }}
      />
    </div>
  );
}
