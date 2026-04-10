'use client';

import { useState, useEffect, useCallback, Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { api } from '@/lib/api';
import { TradeType, UserRole, JobRequestDto, BidStatus } from '@/lib/types';
import { formatGEL } from '@/lib/utils';
import { TradeFilter } from '@/components/craftsmen/TradeFilter';
import { JobRequestCard } from '@/components/jobs/JobRequestCard';
import { BidCard } from '@/components/jobs/BidCard';
import { BidForm } from '@/components/jobs/BidForm';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { EmptyState } from '@/components/ui/EmptyState';
import { GlassCard } from '@/components/ui/GlassCard';

function JobsContent() {
  const searchParams = useSearchParams();
  const { user } = useAuth();

  const initialTrade = searchParams.get('trade')
    ? (Number(searchParams.get('trade')) as TradeType)
    : null;

  const [selectedTrade, setSelectedTrade] = useState<TradeType | null>(initialTrade);
  const [jobs, setJobs] = useState<JobRequestDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedJobId, setSelectedJobId] = useState<string | null>(null);

  const fetchJobs = useCallback(async () => {
    setLoading(true);
    try {
      const data = await api.jobs.list(selectedTrade ? { trade: selectedTrade } : undefined);
      setJobs(data.items);
    } catch {
      // silently handle
    } finally {
      setLoading(false);
    }
  }, [selectedTrade]);

  useEffect(() => {
    fetchJobs();
  }, [fetchJobs]);

  const handleAcceptBid = async (jobId: string, bidId: string) => {
    try {
      await api.jobs.acceptBid(jobId, bidId);
      await fetchJobs();
    } catch {
      // silently handle
    }
  };

  const handleBidSuccess = () => {
    fetchJobs();
    setSelectedJobId(null);
  };

  const selectedJob = jobs.find((j) => j.id === selectedJobId);

  return (
    <div className="min-h-screen page-glow py-8 px-4">
      <div className="max-w-6xl mx-auto">
        {/* Header */}
        <div className="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-4 mb-8">
          <div>
            <h1 className="text-3xl font-bold text-white">
              {'\u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8'}
            </h1>
            <p className="text-slate-400 mt-1">
              {'\u10D8\u10DE\u10DD\u10D5\u10D4 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD \u10D0\u10DC \u10D2\u10D0\u10DC\u10D0\u10D7\u10D0\u10D5\u10E1\u10D4 \u10E8\u10D4\u10DC\u10D8 \u10DB\u10DD\u10D7\u10EE\u10DD\u10D5\u10DC\u10D0'}
            </p>
          </div>
          {user && user.role === UserRole.Customer && (
            <Link href="/jobs/new">
              <Button variant="primary" size="md">
                {'\u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10E1 \u10D2\u10D0\u10DC\u10D7\u10D0\u10D5\u10E1\u10D4\u10D1\u10D0'}
              </Button>
            </Link>
          )}
        </div>

        {/* Trade filter */}
        <TradeFilter selected={selectedTrade} onSelect={setSelectedTrade} />

        {/* Content */}
        {loading ? (
          <div className="flex justify-center py-20">
            <Spinner size="lg" />
          </div>
        ) : jobs.length === 0 ? (
          <EmptyState
            message={'\u10D0\u10DB\u10EF\u10D0\u10DB\u10D0\u10D3 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8 \u10D0\u10E0 \u10D0\u10E0\u10D8\u10E1'}
            icon={'\uD83D\uDCCB'}
          />
        ) : (
          <div className="grid md:grid-cols-2 gap-6 mt-8">
            {jobs.map((job) => (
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
                    <p className="text-slate-300 text-sm mb-4 whitespace-pre-wrap">
                      {selectedJob.description}
                    </p>

                    {/* Meta info */}
                    <div className="flex flex-wrap gap-4 mb-6 text-sm">
                      {selectedJob.budget && (
                        <div className="flex items-center gap-2">
                          <span className="text-slate-500">
                            {'\u10D1\u10D8\u10E3\u10EF\u10D4\u10E2\u10D8:'}
                          </span>
                          <span className="text-amber-400 font-semibold">
                            {formatGEL(selectedJob.budget)}
                          </span>
                        </div>
                      )}
                      <div className="flex items-center gap-2">
                        <span className="text-slate-500">
                          {'\u10D2\u10D0\u10DC\u10DB\u10D0\u10D7\u10D0\u10D5\u10E1\u10D4\u10D1\u10D4\u10DA\u10D8:'}
                        </span>
                        <span className="text-white">{selectedJob.customerName}</span>
                      </div>
                    </div>

                    {/* Bids section */}
                    {selectedJob.bids.length > 0 && (
                      <div className="mb-6">
                        <h3 className="text-white font-semibold text-sm mb-3">
                          {'\u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D4\u10D1\u10D8'} ({selectedJob.bids.length})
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
                        <p className="text-slate-400 text-sm mb-3">
                          {'\u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D8\u10E1 \u10D2\u10D0\u10E1\u10D0\u10D2\u10D6\u10D0\u10D5\u10DC\u10D0\u10D3 \u10D2\u10D0\u10D8\u10D0\u10E0\u10D4\u10D7 \u10D0\u10D5\u10E2\u10DD\u10E0\u10D8\u10D6\u10D0\u10EA\u10D8\u10D0'}
                        </p>
                        <Link href="/auth/login">
                          <Button variant="secondary" size="sm">
                            {'\u10E8\u10D4\u10E1\u10D5\u10DA\u10D0'}
                          </Button>
                        </Link>
                      </div>
                    )}
                  </GlassCard>
                )}
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export default function JobsPage() {
  return (
    <Suspense
      fallback={
        <div className="min-h-screen page-glow flex items-center justify-center">
          <Spinner size="lg" />
        </div>
      }
    >
      <JobsContent />
    </Suspense>
  );
}
