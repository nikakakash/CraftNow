'use client';

import { useCallback, useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import type { JobRequestDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { JobRequestRow } from './JobRequestRow';

const PAGE_SIZE = 20;

interface CustomerJobsTabProps {
  highlightId?: string | null;
}

export function CustomerJobsTab({ highlightId }: CustomerJobsTabProps = {}) {
  const { user } = useAuth();
  const { t } = useLanguage();
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  const fetchJobs = useCallback(async (requestedPage: number) => {
    const isFirst = requestedPage === 1;
    if (isFirst) setLoading(true); else setLoadingMore(true);
    try {
      const data = await api.jobs.my({ page: requestedPage, pageSize: PAGE_SIZE });
      const myJobs = data.items.filter((j) => j.customerId === user?.userId);
      setJobs((prev) => isFirst ? myJobs : [...prev, ...myJobs]);
      setTotalCount(data.totalCount);
      setPage(requestedPage);
    } catch (e) { if (process.env.NODE_ENV === 'development') console.error(e); }
    finally {
      if (isFirst) setLoading(false); else setLoadingMore(false);
    }
  }, [user?.userId]);

  useEffect(() => { fetchJobs(1); }, [fetchJobs]);

  useEffect(() => {
    if (loading || !highlightId) return;
    const target = document.getElementById(`job-${highlightId}`);
    if (!target) return;
    const id = window.setTimeout(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 60);
    return () => window.clearTimeout(id);
  }, [loading, highlightId, jobs.length]);

  // These three all used to `await mutation; await fetchJobs(1)` — two sequential
  // round-trips and a full list re-render to change one row. sendOffer/complete
  // return the updated job, so we splice it in; delete is optimistic + rollback.
  const logDev = (e: unknown) => {
    if (process.env.NODE_ENV === 'development') console.error(e);
  };

  const sendOffer = async (jobId: string, bidId: string) => {
    try {
      const updated = await api.jobs.sendOffer(jobId, bidId);
      setJobs((prev) => prev.map((j) => (j.id === jobId ? updated : j)));
    } catch (e) { logDev(e); }
  };
  const complete = async (jobId: string) => {
    try {
      const updated = await api.jobs.complete(jobId);
      setJobs((prev) => prev.map((j) => (j.id === jobId ? updated : j)));
    } catch (e) { logDev(e); }
  };
  const remove = async (jobId: string) => {
    // Deletion returns 204, so there is nothing to reconcile — drop the row now and
    // put it back if the server refuses.
    const previous = jobs;
    setJobs((prev) => prev.filter((j) => j.id !== jobId));
    try {
      await api.jobs.delete(jobId);
      setTotalCount((n) => Math.max(0, n - 1));
    } catch (e) {
      setJobs(previous);
      logDev(e);
    }
  };

  const hasMore = jobs.length < totalCount;

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (jobs.length === 0) {
    return <EmptyState message={t('dashboard.noJobs')} icon={'📋'} />;
  }

  return (
    <div className="flex flex-col gap-3">
      {jobs.map((job) => (
        <JobRequestRow
          key={job.id}
          job={job}
          isOwner
          highlighted={highlightId === job.id}
          onSendOffer={sendOffer}
          onComplete={complete}
          onDelete={remove}
        />
      ))}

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
    </div>
  );
}
