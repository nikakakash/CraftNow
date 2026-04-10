'use client';

import { useState, useEffect } from 'react';
import { useParams } from 'next/navigation';
import Link from 'next/link';
import { CraftsmanProfile, UserRole } from '@/lib/types';
import { TRADE_LABELS } from '@/lib/constants';
import { api } from '@/lib/api';
import { getInitials } from '@/lib/utils';
import { useAuth } from '@/lib/auth-context';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';
import { StarRating } from '@/components/ui/StarRating';
import { Spinner } from '@/components/ui/Spinner';
import { Textarea } from '@/components/ui/Textarea';
import { BookingForm } from '@/components/craftsmen/BookingForm';

export default function CraftsmanProfilePage() {
  const params = useParams<{ id: string }>();
  const { user } = useAuth();

  const [craftsman, setCraftsman] = useState<CraftsmanProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [notFound, setNotFound] = useState(false);
  const [bookingOpen, setBookingOpen] = useState(false);

  // Review form state
  const [reviewRating, setReviewRating] = useState(0);
  const [reviewComment, setReviewComment] = useState('');
  const [reviewLoading, setReviewLoading] = useState(false);
  const [reviewSuccess, setReviewSuccess] = useState(false);
  const [reviewError, setReviewError] = useState('');

  useEffect(() => {
    if (!params.id) return;
    setLoading(true);
    api.craftsmen
      .get(params.id)
      .then((data) => setCraftsman(data))
      .catch(() => setNotFound(true))
      .finally(() => setLoading(false));
  }, [params.id]);

  const handleReviewSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!craftsman || reviewRating === 0) return;
    setReviewLoading(true);
    setReviewError('');
    try {
      await api.reviews.create(craftsman.id, {
        rating: reviewRating,
        comment: reviewComment || undefined,
      });
      setReviewSuccess(true);
      setReviewRating(0);
      setReviewComment('');
      // Refresh craftsman data to get updated rating
      const updated = await api.craftsmen.get(craftsman.id);
      setCraftsman(updated);
    } catch (err) {
      setReviewError(err instanceof Error ? err.message : '\u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D0 \u10D5\u10D4\u10E0 \u10D2\u10D0\u10D8\u10D2\u10D6\u10D0\u10D5\u10DC\u10D0');
    } finally {
      setReviewLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center page-glow">
        <Spinner size="lg" />
      </div>
    );
  }

  if (notFound || !craftsman) {
    return (
      <div className="min-h-screen flex flex-col items-center justify-center page-glow gap-4">
        <p className="text-xl text-slate-400">
          {'\u10EE\u10D4\u10DA\u10DD\u10E1\u10D0\u10DC\u10D8 \u10D5\u10D4\u10E0 \u10DB\u10DD\u10D8\u10EB\u10D4\u10D1\u10DC\u10D0'}
        </p>
        <Link href="/craftsmen">
          <Button variant="secondary">{'\u10E3\u10D9\u10D0\u10DC \u10D3\u10D0\u10D1\u10E0\u10E3\u10DC\u10D4\u10D1\u10D0'}</Button>
        </Link>
      </div>
    );
  }

  return (
    <div className="page-glow min-h-screen py-8 px-4 max-w-4xl mx-auto">
      {/* ===== PROFILE CARD ===== */}
      <GlassCard hover={false} className="p-8 animate-fade-in">
        <div className="flex flex-col md:flex-row gap-6">
          {/* Avatar */}
          <div className="w-20 h-20 rounded-full bg-gradient-to-br from-amber-500 to-red-500 flex items-center justify-center text-navy-900 font-bold text-2xl shrink-0 mx-auto md:mx-0">
            {getInitials(craftsman.fullName)}
          </div>

          {/* Info */}
          <div className="flex-1 text-center md:text-left">
            <h1 className="text-2xl md:text-3xl font-bold text-white">
              {craftsman.fullName}
            </h1>
            <p className="text-slate-400 mt-1">{craftsman.city}</p>

            {/* Availability */}
            <div className="flex items-center gap-2 mt-3 justify-center md:justify-start">
              <span
                className={`w-2.5 h-2.5 rounded-full ${
                  craftsman.isAvailable ? 'bg-emerald-400 shadow-[0_0_8px_rgba(52,211,153,0.5)]' : 'bg-red-400'
                }`}
              />
              <span className={craftsman.isAvailable ? 'text-emerald-400 text-sm' : 'text-red-400 text-sm'}>
                {craftsman.isAvailable
                  ? '\u10EE\u10D4\u10DA\u10DB\u10D8\u10E1\u10D0\u10EC\u10D5\u10D3\u10DD\u10DB\u10D8\u10D0'
                  : '\u10D0\u10E0 \u10D0\u10E0\u10D8\u10E1 \u10EE\u10D4\u10DA\u10DB\u10D8\u10E1\u10D0\u10EC\u10D5\u10D3\u10DD\u10DB\u10D8'}
              </span>
            </div>

            {/* Trade badges */}
            <div className="flex flex-wrap gap-2 mt-4 justify-center md:justify-start">
              {craftsman.trades.map((trade) => (
                <span
                  key={trade}
                  className="px-3 py-1 bg-amber-500/15 border border-amber-500/30 rounded-lg text-sm text-amber-400 font-medium"
                >
                  {TRADE_LABELS[trade]}
                </span>
              ))}
            </div>

            {/* Rating */}
            <div className="flex items-center gap-2 mt-4 justify-center md:justify-start">
              <StarRating rating={craftsman.averageRating} />
              <span className="text-slate-400 text-sm">
                ({craftsman.reviewCount} {'\u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D0'})
              </span>
            </div>

            {/* Bio */}
            {craftsman.bio && (
              <p className="text-slate-300 mt-4 leading-relaxed">{craftsman.bio}</p>
            )}
          </div>
        </div>
      </GlassCard>

      {/* ===== ACTION BUTTONS ===== */}
      <div className="flex flex-col sm:flex-row gap-4 mt-6 animate-slide-up stagger-1">
        {user ? (
          <Button size="lg" onClick={() => setBookingOpen(true)}>
            {'\u10D3\u10D0\u10EF\u10D0\u10D5\u10E8\u10DC\u10D4'}
          </Button>
        ) : (
          <Link href="/auth/login">
            <Button variant="secondary" size="lg">
              {'\u10E8\u10D4\u10E1\u10D5\u10DA\u10D0 \u10D3\u10D0\u10EF\u10D0\u10D5\u10E8\u10DC\u10D8\u10E1\u10D7\u10D5\u10D8\u10E1'}
            </Button>
          </Link>
        )}

        {craftsman.whatsAppLink && (
          <a href={craftsman.whatsAppLink} target="_blank" rel="noopener noreferrer">
            <Button
              variant="secondary"
              size="lg"
              className="bg-emerald-500/20 text-emerald-400 border-emerald-500/30 hover:bg-emerald-500/30 hover:border-emerald-500/50 w-full"
            >
              WhatsApp-{'\u10D8\u10D7 \u10D3\u10D0\u10D9\u10D0\u10D5\u10E8\u10D8\u10E0\u10D4\u10D1\u10D0'}
            </Button>
          </a>
        )}
      </div>

      {/* ===== REVIEWS SECTION ===== */}
      <div className="mt-12 animate-slide-up stagger-2">
        <h2 className="text-xl font-bold mb-6">
          {'\u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D4\u10D1\u10D8'} ({craftsman.reviewCount})
        </h2>

        {/* Aggregate rating display */}
        <GlassCard hover={false} className="p-6 mb-8">
          <div className="flex items-center gap-4">
            <span className="text-4xl font-extrabold gradient-text">
              {craftsman.averageRating.toFixed(1)}
            </span>
            <div>
              <StarRating rating={craftsman.averageRating} size="lg" />
              <p className="text-slate-400 text-sm mt-1">
                {craftsman.reviewCount} {'\u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D0 \u10EF\u10D0\u10DB\u10E8\u10D8'}
              </p>
            </div>
          </div>
        </GlassCard>

        {/* Review form - only for logged-in customers */}
        {user && user.role === UserRole.Customer && (
          <GlassCard hover={false} className="p-6">
            <h3 className="text-lg font-semibold mb-4">
              {'\u10D3\u10D0\u10E2\u10DD\u10D5\u10D4 \u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D0'}
            </h3>

            {reviewSuccess ? (
              <div className="p-4 rounded-lg bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-sm text-center">
                {'\u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D0 \u10EC\u10D0\u10E0\u10DB\u10D0\u10E2\u10D4\u10D1\u10D8\u10D7 \u10D2\u10D0\u10D8\u10D2\u10D6\u10D0\u10D5\u10DC\u10D0!'}
              </div>
            ) : (
              <form onSubmit={handleReviewSubmit} className="flex flex-col gap-4">
                {reviewError && (
                  <div className="p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
                    {reviewError}
                  </div>
                )}

                <div>
                  <label className="block text-sm text-slate-400 mb-2">
                    {'\u10E8\u10D4\u10E4\u10D0\u10E1\u10D4\u10D1\u10D0'}
                  </label>
                  <StarRating
                    rating={reviewRating}
                    interactive
                    onRate={setReviewRating}
                    size="lg"
                  />
                </div>

                <Textarea
                  label={'\u10D9\u10DD\u10DB\u10D4\u10DC\u10E2\u10D0\u10E0\u10D8 (\u10D0\u10E0\u10D0\u10E1\u10D0\u10D5\u10D0\u10DA\u10D3\u10D4\u10D1\u10E3\u10DA\u10DD)'}
                  value={reviewComment}
                  onChange={(e) => setReviewComment(e.target.value)}
                  placeholder={'\u10D3\u10D0\u10EC\u10D4\u10E0\u10D4\u10D7 \u10D7\u10E5\u10D5\u10D4\u10DC\u10D8 \u10D2\u10D0\u10DB\u10DD\u10EA\u10D3\u10D8\u10DA\u10D4\u10D1\u10D0...'}
                  rows={3}
                />

                <Button
                  type="submit"
                  disabled={reviewRating === 0 || reviewLoading}
                  loading={reviewLoading}
                  className="self-start"
                >
                  {'\u10D2\u10D0\u10D2\u10D6\u10D0\u10D5\u10DC\u10D0'}
                </Button>
              </form>
            )}
          </GlassCard>
        )}
      </div>

      {/* ===== BOOKING MODAL ===== */}
      <BookingForm
        craftsman={craftsman}
        isOpen={bookingOpen}
        onClose={() => setBookingOpen(false)}
      />
    </div>
  );
}
