'use client';

import { useState, useEffect } from 'react';
import { useParams } from 'next/navigation';
import Link from 'next/link';
import { CraftsmanProfile, UserRole, ReviewDto, AvailableSlot } from '@/lib/types';
import { api } from '@/lib/api';
import { getInitials, timeAgo, imageUrl } from '@/lib/utils';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { TRADE_KEYS } from '@/lib/constants';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';
import { StarRating } from '@/components/ui/StarRating';
import { Spinner } from '@/components/ui/Spinner';
import { Textarea } from '@/components/ui/Textarea';
import { BookingForm } from '@/components/craftsmen/BookingForm';

export default function CraftsmanProfilePage() {
  const params = useParams<{ id: string }>();
  const { user } = useAuth();
  const { t, locale } = useLanguage();

  const [craftsman, setCraftsman] = useState<CraftsmanProfile | null>(null);
  const [reviews, setReviews] = useState<ReviewDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [notFound, setNotFound] = useState(false);
  const [bookingOpen, setBookingOpen] = useState(false);

  // Review form state
  const [reviewRating, setReviewRating] = useState(0);
  const [reviewComment, setReviewComment] = useState('');
  const [reviewLoading, setReviewLoading] = useState(false);
  const [reviewSuccess, setReviewSuccess] = useState(false);
  const [reviewError, setReviewError] = useState('');

  const fetchReviews = () => {
    if (!params.id) return;
    api.reviews.list(params.id).then(setReviews).catch(() => {});
  };

  useEffect(() => {
    if (!params.id) return;
    setLoading(true);
    api.craftsmen
      .get(params.id)
      .then((data) => setCraftsman(data))
      .catch(() => setNotFound(true))
      .finally(() => setLoading(false));
    fetchReviews();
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
      const updated = await api.craftsmen.get(craftsman.id);
      setCraftsman(updated);
      fetchReviews();
    } catch (err) {
      setReviewError(err instanceof Error ? err.message : t('craftsmanProfile.reviewFailed'));
    } finally {
      setReviewLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (notFound || !craftsman) {
    return (
      <div className="min-h-screen flex flex-col items-center justify-center gap-4">
        <p className="text-xl text-stone-500 dark:text-stone-400">
          {t('craftsmanProfile.notFound')}
        </p>
        <Link href="/craftsmen">
          <Button variant="secondary">{t('craftsmanProfile.goBack')}</Button>
        </Link>
      </div>
    );
  }

  return (
    <div className="min-h-screen py-8 px-4 max-w-4xl mx-auto">
      {/* ===== PROFILE CARD ===== */}
      <GlassCard hover={false} className="p-8 animate-fade-in">
        <div className="flex flex-col md:flex-row gap-6">
          {/* Avatar */}
          <div className="w-20 h-20 rounded-full bg-gradient-to-br from-amber-500 to-red-500 flex items-center justify-center text-stone-900 font-bold text-2xl shrink-0 mx-auto md:mx-0">
            {getInitials(craftsman.fullName)}
          </div>

          {/* Info */}
          <div className="flex-1 text-center md:text-left">
            <h1 className="text-2xl md:text-3xl font-bold text-stone-900 dark:text-stone-100">
              {craftsman.fullName}
            </h1>
            <p className="text-stone-500 dark:text-stone-400 mt-1">{craftsman.city}</p>

            {/* Availability */}
            <div className="flex items-center gap-2 mt-3 justify-center md:justify-start">
              <span
                className={`w-2.5 h-2.5 rounded-full ${
                  craftsman.isAvailable ? 'bg-green-600 shadow-[0_0_8px_rgba(22,163,74,0.5)]' : 'bg-red-600'
                }`}
              />
              <span className={craftsman.isAvailable ? 'text-green-600 dark:text-green-400 text-sm' : 'text-red-600 dark:text-red-400 text-sm'}>
                {craftsman.isAvailable
                  ? t('craftsmanProfile.available')
                  : t('craftsmanProfile.notAvailable')}
              </span>
            </div>

            {/* Trade badges */}
            <div className="flex flex-wrap gap-2 mt-4 justify-center md:justify-start">
              {craftsman.trades.map((trade) => (
                <span
                  key={trade}
                  className="px-3 py-1 bg-amber-500/15 border border-amber-500/30 rounded-lg text-sm text-amber-600 dark:text-amber-400 font-medium"
                >
                  {t(`trades.${TRADE_KEYS[trade]}`)}
                </span>
              ))}
            </div>

            {/* Rating */}
            <div className="flex items-center gap-2 mt-4 justify-center md:justify-start">
              <StarRating rating={craftsman.averageRating} />
              <span className="text-stone-500 dark:text-stone-400 text-sm">
                ({craftsman.reviewCount} {t('craftsmanProfile.reviewCount')})
              </span>
            </div>

            {/* Bio */}
            {craftsman.bio && (
              <p className="text-stone-700 dark:text-stone-300 mt-4 leading-relaxed">{craftsman.bio}</p>
            )}
          </div>
        </div>
      </GlassCard>

      {/* ===== ACTION BUTTONS ===== */}
      <div className="flex flex-col sm:flex-row gap-4 mt-6 animate-slide-up">
        {user ? (
          <Button size="lg" onClick={() => setBookingOpen(true)}>
            {t('craftsmanProfile.book')}
          </Button>
        ) : (
          <Link href="/auth/login">
            <Button variant="secondary" size="lg">
              {t('craftsmanProfile.loginToBook')}
            </Button>
          </Link>
        )}

        {user && (
          <Link href={`/messages/${craftsman.id}`}>
            <Button
              variant="secondary"
              size="lg"
              className="bg-indigo-50 text-indigo-600 border-indigo-200 hover:bg-indigo-100 hover:border-indigo-300 w-full"
            >
              {t('messages.sendMessage')}
            </Button>
          </Link>
        )}

        {craftsman.whatsAppLink && (
          <a href={craftsman.whatsAppLink} target="_blank" rel="noopener noreferrer">
            <Button
              variant="secondary"
              size="lg"
              className="bg-green-50 text-green-600 border-green-200 hover:bg-green-100 hover:border-green-300 w-full"
            >
              {t('craftsmanProfile.whatsappContact')}
            </Button>
          </a>
        )}
      </div>

      {/* ===== PORTFOLIO GALLERY ===== */}
      {craftsman.portfolioUrls && craftsman.portfolioUrls.length > 0 && (
        <div className="mt-8 animate-slide-up">
          <h2 className="text-xl font-bold mb-4">{t('craftsmanProfile.portfolio')}</h2>
          <div className="grid grid-cols-2 md:grid-cols-3 gap-3">
            {craftsman.portfolioUrls.map((url, i) => (
              <div key={i} className="cursor-pointer aspect-video rounded-xl overflow-hidden border border-stone-300 dark:border-stone-700 hover:border-amber-500/30 transition-colors">
                <img src={imageUrl(url)} alt="" className="w-full h-full object-cover hover:scale-105 transition-transform duration-300" />
              </div>
            ))}
          </div>
        </div>
      )}

      {/* ===== AVAILABILITY SCHEDULE ===== */}
      {craftsman.availabilitySchedule && (() => {
        try {
          const slots: AvailableSlot[] = JSON.parse(craftsman.availabilitySchedule);
          if (slots.length === 0) return null;
          const dayNames = [t('days.sun'), t('days.mon'), t('days.tue'), t('days.wed'), t('days.thu'), t('days.fri'), t('days.sat')];
          return (
            <div className="mt-8">
              <h2 className="text-xl font-bold mb-4">{t('craftsmanProfile.schedule')}</h2>
              <GlassCard hover={false} className="p-4">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
                  {slots.map((slot, i) => (
                    <div key={i} className="flex items-center justify-between py-1.5 px-3 rounded-lg bg-stone-50 dark:bg-stone-800/50">
                      <span className="text-sm font-medium text-stone-900 dark:text-stone-100">{dayNames[slot.dayOfWeek]}</span>
                      <span className="text-sm text-green-600 dark:text-green-400">{slot.startTime} - {slot.endTime}</span>
                    </div>
                  ))}
                </div>
              </GlassCard>
            </div>
          );
        } catch { return null; }
      })()}

      {/* ===== REVIEWS SECTION ===== */}
      <div className="mt-12 animate-slide-up">
        <h2 className="text-xl font-bold mb-6">
          {t('craftsmanProfile.reviewsTitle')} ({craftsman.reviewCount})
        </h2>

        {/* Aggregate rating display */}
        <GlassCard hover={false} className="p-6 mb-8">
          <div className="flex items-center gap-4">
            <span className="text-4xl font-extrabold text-stone-900 dark:text-stone-100">
              {craftsman.averageRating.toFixed(1)}
            </span>
            <div>
              <StarRating rating={craftsman.averageRating} size="lg" />
              <p className="text-stone-500 dark:text-stone-400 text-sm mt-1">
                {craftsman.reviewCount} {t('craftsmanProfile.reviewsTotal')}
              </p>
            </div>
          </div>
        </GlassCard>

        {/* Individual reviews list */}
        {reviews.length > 0 && (
          <div className="flex flex-col gap-4 mb-8">
            {reviews.map((review) => (
              <GlassCard key={review.id} hover={false} className="p-5">
                <div className="flex items-start justify-between mb-2">
                  <div>
                    <span className="text-stone-900 dark:text-stone-100 text-sm font-medium">{review.reviewerName}</span>
                    <span className="text-stone-400 dark:text-stone-500 text-xs ml-3">{timeAgo(review.createdAt, locale)}</span>
                  </div>
                  <StarRating rating={review.rating} size="sm" />
                </div>
                {review.comment && (
                  <p className="text-stone-500 dark:text-stone-400 text-sm mt-2">{review.comment}</p>
                )}
              </GlassCard>
            ))}
          </div>
        )}

        {/* Review form - only for logged-in customers */}
        {user && user.role === UserRole.Customer && (
          <GlassCard hover={false} className="p-6">
            <h3 className="text-lg font-semibold mb-4">
              {t('craftsmanProfile.leaveReview')}
            </h3>

            {reviewSuccess ? (
              <div className="p-4 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm text-center">
                {t('craftsmanProfile.reviewSuccess')}
              </div>
            ) : (
              <form onSubmit={handleReviewSubmit} className="flex flex-col gap-4">
                {reviewError && (
                  <div className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
                    {reviewError}
                  </div>
                )}

                <div>
                  <label className="block text-sm text-stone-500 dark:text-stone-400 mb-2">
                    {t('craftsmanProfile.ratingLabel')}
                  </label>
                  <StarRating
                    rating={reviewRating}
                    interactive
                    onRate={setReviewRating}
                    size="lg"
                  />
                </div>

                <Textarea
                  label={t('craftsmanProfile.commentOptional')}
                  value={reviewComment}
                  onChange={(e) => setReviewComment(e.target.value)}
                  placeholder={t('craftsmanProfile.commentPlaceholder')}
                  rows={3}
                />

                <Button
                  type="submit"
                  disabled={reviewRating === 0 || reviewLoading}
                  loading={reviewLoading}
                  className="self-start"
                >
                  {t('common.submit')}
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
