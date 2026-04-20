'use client';

import { useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import type { JobRequestDto } from '@/lib/types';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { JobRequestRow } from './JobRequestRow';

export function CraftsmanBidsTab() {
  const { user } = useAuth();
  const { t } = useLanguage();
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.jobs.my()
      .then((data) => setJobs(data.filter((j) => j.bids.some((b) => b.craftsmanId === user?.userId))))
      .catch(() => {})
      .finally(() => setLoading(false));
  }, [user?.userId]);

  if (loading) {
    return <div className="flex justify-center py-16"><Spinner size="lg" /></div>;
  }
  if (jobs.length === 0) {
    return <EmptyState message={t('dashboard.noBids')} icon={'\uD83D\uDCDD'} />;
  }

  return (
    <div className="flex flex-col gap-3">
      {jobs.map((job) => (
        <JobRequestRow key={job.id} job={job} isOwner={false} />
      ))}
    </div>
  );
}
