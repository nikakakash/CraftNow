'use client';

import { useCallback, useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import type { JobRequestDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { JobRequestRow } from './JobRequestRow';

export function CustomerJobsTab() {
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
          onAcceptBid={acceptBid}
          onComplete={complete}
          onDelete={remove}
        />
      ))}
    </div>
  );
}
