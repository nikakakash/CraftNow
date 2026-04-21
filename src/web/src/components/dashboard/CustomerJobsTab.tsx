'use client';

import { useCallback, useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import type { JobRequestDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { JobRequestRow } from './JobRequestRow';

interface CustomerJobsTabProps {
  /**
   * Job id to scroll to + visually highlight on mount. Sourced from the
   * `?highlight=` query param that bid-notification links carry — see
   * `JobRequestService.PlaceBidAsync` on the backend.
   */
  highlightId?: string | null;
}

export function CustomerJobsTab({ highlightId }: CustomerJobsTabProps = {}) {
  const { user } = useAuth();
  const { t } = useLanguage();
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchJobs = useCallback(async () => {
    try {
      const data = await api.jobs.my();
      setJobs(data.filter((j) => j.customerId === user?.userId));
    } catch { /* silently handle */ }
    finally { setLoading(false); }
  }, [user?.userId]);

  useEffect(() => { fetchJobs(); }, [fetchJobs]);

  // After jobs load, if a highlight id is queued, scroll the matching row into
  // view. Small timeout gives the DOM a paint tick before we measure offsets.
  useEffect(() => {
    if (loading || !highlightId) return;
    const target = document.getElementById(`job-${highlightId}`);
    if (!target) return;
    const id = window.setTimeout(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 60);
    return () => window.clearTimeout(id);
  }, [loading, highlightId, jobs.length]);

  const acceptBid = async (jobId: string, bidId: string) => {
    try { await api.jobs.acceptBid(jobId, bidId); await fetchJobs(); } catch {}
  };
  const complete = async (jobId: string) => {
    try { await api.jobs.complete(jobId); await fetchJobs(); } catch {}
  };
  const remove = async (jobId: string) => {
    try { await api.jobs.delete(jobId); await fetchJobs(); } catch {}
  };

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (jobs.length === 0) {
    return <EmptyState message={t('dashboard.noJobs')} icon={'\uD83D\uDCCB'} />;
  }

  return (
    <div className="flex flex-col gap-3">
      {jobs.map((job) => (
        <JobRequestRow
          key={job.id}
          job={job}
          isOwner
          highlighted={highlightId === job.id}
          onAcceptBid={acceptBid}
          onComplete={complete}
          onDelete={remove}
        />
      ))}
    </div>
  );
}
