'use client';

import { useEffect, useMemo, useState } from 'react';
import { useParams } from 'next/navigation';
import Link from 'next/link';
import { AvailableSlot, CraftsmanProfile, ReviewDto, UserRole } from '@/lib/types';
import { api } from '@/lib/api';
import { imageUrl, timeAgo } from '@/lib/utils';
import { useAuth } from '@/lib/auth-context';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { TRADE_KEYS } from '@/lib/constants';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { Textarea } from '@/components/ui/Textarea';
import { BookingForm } from '@/components/craftsmen/BookingForm';
import { Kicker } from '@/components/editorial/Kicker';
import { Reveal } from '@/components/editorial/Reveal';
import { Photo } from '@/components/editorial/Photo';
import { Stars } from '@/components/editorial/Stars';
import { Ornament } from '@/components/editorial/Ornament';

type TabId = 'about' | 'work' | 'reviews' | 'availability';

/**
 * Editorial profile page. Mirrors the `cn/Profile.jsx` reference but only uses
 * data actually on <see cref="CraftsmanProfile"/> — no invented fields (response
 * time, years active, completion rate, hourly rate, etc.). Tabs are hidden when
 * their backing data is empty, so the page never shows empty shells.
 */
export default function CraftsmanProfilePage() {
  const params = useParams<{ id: string }>();
  const { user } = useAuth();
  const { t, locale } = useLanguage();
  const errMsg = useErrorMessage();

  const [craftsman, setCraftsman] = useState<CraftsmanProfile | null>(null);
  const [reviews, setReviews] = useState<ReviewDto[]>([]);
  const [reviewsPage, setReviewsPage] = useState(1);
  const [reviewsTotal, setReviewsTotal] = useState(0);
  const [reviewsLoadingMore, setReviewsLoadingMore] = useState(false);
  const [loading, setLoading] = useState(true);
  const [notFound, setNotFound] = useState(false);
  const [bookingOpen, setBookingOpen] = useState(false);
  const [tab, setTab] = useState<TabId>('about');

  // Review submission state — same logic as before, just re-skinned below.
  const [reviewRating, setReviewRating] = useState(0);
  const [reviewComment, setReviewComment] = useState('');
  const [reviewLoading, setReviewLoading] = useState(false);
  const [reviewSuccess, setReviewSuccess] = useState(false);
  const [reviewError, setReviewError] = useState('');

  const fetchReviews = (requestedPage = 1) => {
    if (!params.id) return;
    if (requestedPage > 1) setReviewsLoadingMore(true);
    // L4: log failure rather than silently swallowing so we don't miss a
    // broken review-list endpoint in dev.
    api.reviews.list(params.id, { page: requestedPage })
      .then((data) => {
        setReviews((prev) => (requestedPage === 1 ? data.items : [...prev, ...data.items]));
        setReviewsTotal(data.totalCount);
        setReviewsPage(requestedPage);
      })
      .catch(err => console.warn('[reviews] fetch failed:', err))
      .finally(() => setReviewsLoadingMore(false));
  };

  useEffect(() => {
    if (!params.id) return;
    setLoading(true);
    api.craftsmen
      .get(params.id)
      .then(setCraftsman)
      .catch(() => setNotFound(true))
      .finally(() => setLoading(false));
    fetchReviews();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [params.id]);

  // ===== Derived data =====

  // Parse availabilitySchedule JSON — AvailableSlot[] or empty/invalid.
  const slots: AvailableSlot[] = useMemo(() => {
    if (!craftsman?.availabilitySchedule) return [];
    try {
      const parsed = JSON.parse(craftsman.availabilitySchedule) as AvailableSlot[];
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }, [craftsman?.availabilitySchedule]);

  // Per-day slot counts (Mon-first, reference ordering).
  const slotsPerDay = useMemo(() => {
    // dayOfWeek in the persisted JSON is 0=Sun ... 6=Sat (JS convention).
    // We render Monday first, so reorder: Mon(1)..Sun(0).
    const orderedDays = [1, 2, 3, 4, 5, 6, 0];
    return orderedDays.map((dow) => ({
      dow,
      count: slots.filter((s) => s.dayOfWeek === dow).length,
    }));
  }, [slots]);

  // Review histogram. Read from the server-computed breakdown, NOT from the loaded
  // `reviews` array — reviews are paginated, so counting them client-side would only
  // describe the first page and would shift every time "load more" was pressed.
  // ratingBreakdown is index 0 = 1★ .. index 4 = 5★.
  const histogram = useMemo(() => {
    const breakdown = craftsman?.ratingBreakdown ?? [];
    const total = breakdown.reduce((sum, n) => sum + n, 0);
    return [5, 4, 3, 2, 1].map((n) => {
      const count = breakdown[n - 1] ?? 0;
      const pct = total > 0 ? Math.round((count / total) * 100) : 0;
      return { n, count, pct };
    });
  }, [craftsman?.ratingBreakdown]);

  // Split name for italic-last-name headline. Falls back to single-span if
  // the name has no spaces (e.g. mononym).
  const nameParts = useMemo(() => {
    if (!craftsman) return { head: '', tail: '' };
    const parts = craftsman.fullName.trim().split(/\s+/);
    if (parts.length < 2) return { head: '', tail: craftsman.fullName };
    const tail = parts.pop()!;
    return { head: parts.join(' '), tail };
  }, [craftsman]);

  // Tab visibility — hide tabs whose data is empty so we never show empty shells.
  const hasPortfolio = (craftsman?.portfolioUrls?.length ?? 0) > 0;
  const hasAvailability = slots.length > 0;

  const tabs: { id: TabId; label: string; visible: boolean }[] = [
    { id: 'about', label: t('craftsmanProfile.tabAbout') || 'About', visible: true },
    { id: 'work', label: t('craftsmanProfile.tabWork') || 'Past work', visible: hasPortfolio },
    { id: 'reviews', label: t('craftsmanProfile.tabReviews') || 'Reviews', visible: true },
    {
      id: 'availability',
      label: t('craftsmanProfile.tabAvailability') || 'Availability',
      visible: hasAvailability,
    },
  ];

  // If the active tab becomes hidden (e.g. we defaulted to availability but the
  // data couldn't parse), fall back to About.
  useEffect(() => {
    if (!tabs.find((t) => t.id === tab && t.visible)) {
      setTab('about');
    }
  }, [tab, tabs]);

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
      setReviewError(errMsg(err));
    } finally {
      setReviewLoading(false);
    }
  };

  // ===== Loading / not-found states =====

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (notFound || !craftsman) {
    return (
      <div className="min-h-screen flex flex-col items-center justify-center gap-4 container">
        <Kicker>{t('craftsmanProfile.notFound')}</Kicker>
        <Link href="/craftsmen">
          <Button variant="secondary">{t('craftsmanProfile.goBack')}</Button>
        </Link>
      </div>
    );
  }

  const primaryTrade = craftsman.trades[0];
  const tradeSubtitle = primaryTrade != null ? t(`trades.${TRADE_KEYS[primaryTrade]}`) : '';
  const dayLabels = [
    t('days.sun'),
    t('days.mon'),
    t('days.tue'),
    t('days.wed'),
    t('days.thu'),
    t('days.fri'),
    t('days.sat'),
  ];

  return (
    <div style={{ paddingTop: 88 }}>
      {/* ===== Breadcrumb ===== */}
      <div className="container" style={{ padding: '24px 28px 0' }}>
        <div
          className="mono"
          style={{
            fontSize: 11,
            opacity: 0.5,
            letterSpacing: '0.08em',
            textTransform: 'uppercase',
          }}
        >
          <Link href="/" className="marker-link">
            CraftNow
          </Link>
          {' / '}
          <Link href="/craftsmen" className="marker-link">
            {t('nav.craftsmen')}
          </Link>
          {craftsman.city && (
            <>
              {' / '}
              <span>{craftsman.city}</span>
            </>
          )}
        </div>
      </div>

      {/* ===== Hero ===== */}
      <section style={{ padding: '40px 0 60px' }}>
        <div className="container">
          <div
            className="profile-hero"
            style={{
              display: 'grid',
              gridTemplateColumns: '1fr 1.1fr',
              gap: 60,
              alignItems: 'center',
            }}
          >
            <Reveal>
              <Photo
                label={craftsman.fullName}
                aspect="4/5"
                src={craftsman.profilePhotoUrl ? imageUrl(craftsman.profilePhotoUrl) : undefined}
                style={{ borderRadius: 14 }}
              />
            </Reveal>

            <Reveal delay={100}>
              {/* Badges row */}
              <div
                style={{
                  display: 'flex',
                  gap: 8,
                  marginBottom: 24,
                  flexWrap: 'wrap',
                }}
              >
                {craftsman.isVerified && (
                  <span style={chipBadge()}>
                    <svg
                      width="11"
                      height="11"
                      viewBox="0 0 24 24"
                      fill="var(--accent)"
                      aria-hidden
                    >
                      <path d="M12 2l2.4 4.8 5.3.8-3.8 3.7.9 5.3L12 14l-4.8 2.5.9-5.3L4.3 7.6l5.3-.8L12 2z" />
                    </svg>
                    {t('statuses.verified') !== 'statuses.verified'
                      ? t('statuses.verified')
                      : t('map.verified')}
                  </span>
                )}
                {craftsman.isAvailable && (
                  <span
                    style={{
                      ...chipBadge(),
                      background: '#2FB673',
                      color: 'white',
                      borderColor: 'transparent',
                    }}
                  >
                    <span
                      className="pulse"
                      style={{
                        width: 5,
                        height: 5,
                        borderRadius: '50%',
                        background: 'white',
                      }}
                    />
                    {t('craftsmanProfile.available')}
                  </span>
                )}
                {craftsman.city && <span style={chipBadge()}>{craftsman.city}</span>}
              </div>

              {/* Name — giant serif, italic last name in accent */}
              <h1
                className="serif"
                style={{
                  fontSize: 'clamp(40px, 5.5vw, 84px)',
                  lineHeight: 1.0,
                  letterSpacing: '-0.025em',
                  fontWeight: 400,
                  margin: 0,
                }}
              >
                {nameParts.head && <>{nameParts.head} </>}
                <em style={{ color: 'var(--accent)' }}>{nameParts.tail}</em>
              </h1>

              {tradeSubtitle && (
                <div
                  style={{
                    fontSize: 20,
                    opacity: 0.75,
                    marginTop: 16,
                    marginBottom: 32,
                  }}
                >
                  {tradeSubtitle}
                </div>
              )}

              {/* Rating row */}
              <div
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  gap: 24,
                  marginBottom: 32,
                  flexWrap: 'wrap',
                }}
              >
                <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                  <Stars rating={craftsman.averageRating} size={16} />
                  <span className="serif" style={{ fontSize: 28 }}>
                    {craftsman.averageRating.toFixed(2)}
                  </span>
                  <span style={{ fontSize: 13, opacity: 0.55 }}>
                    ({craftsman.reviewCount} {t('craftsmen.reviews').toLowerCase()})
                  </span>
                </div>
              </div>

              {/* CTAs */}
              <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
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
                    <Button variant="secondary" size="lg">
                      {t('messages.sendMessage')}
                    </Button>
                  </Link>
                )}
                {craftsman.whatsAppLink && (
                  <a
                    href={craftsman.whatsAppLink}
                    target="_blank"
                    rel="noopener noreferrer"
                  >
                    <Button variant="ghost" size="lg">
                      {t('craftsmanProfile.whatsappContact')}
                    </Button>
                  </a>
                )}
              </div>
            </Reveal>
          </div>
        </div>

        <style>{`
          @media (max-width: 900px) {
            .profile-hero { grid-template-columns: 1fr !important; gap: 36px !important; }
          }
        `}</style>
      </section>

      {/* ===== Sticky tab nav ===== */}
      <section
        style={{
          position: 'sticky',
          top: 72,
          background: 'var(--paper)',
          zIndex: 20,
          borderTop: '1px solid var(--line-soft)',
          borderBottom: '1px solid var(--line-soft)',
        }}
      >
        <div className="container" style={{ display: 'flex', gap: 'clamp(12px, 3vw, 30px)', overflowX: 'auto' }}>
          {tabs
            .filter((tb) => tb.visible)
            .map((tb) => (
              <button
                key={tb.id}
                onClick={() => setTab(tb.id)}
                style={{
                  padding: '18px 0',
                  border: 'none',
                  background: 'transparent',
                  borderBottom: `2px solid ${tab === tb.id ? 'var(--accent)' : 'transparent'}`,
                  color: tab === tb.id ? 'var(--ink)' : 'inherit',
                  opacity: tab === tb.id ? 1 : 0.6,
                  fontFamily: 'inherit',
                  fontSize: 14,
                  cursor: 'pointer',
                  fontWeight: 500,
                  whiteSpace: 'nowrap',
                }}
              >
                {tb.label}
              </button>
            ))}
        </div>
      </section>

      {/* ===== Tab content ===== */}
      <section style={{ padding: '60px 0 120px' }}>
        <div className="container">
          {/* --- About tab --- */}
          {tab === 'about' && (
            <div
              className="about-grid"
              style={{ display: 'grid', gridTemplateColumns: '2fr 1fr', gap: 'clamp(24px, 4vw, 60px)' }}
            >
              <div>
                <Kicker className="mb-5">
                  {t('craftsmanProfile.aboutKicker') || 'The craftsman'}
                </Kicker>
                {craftsman.bio ? (
                  <p
                    className="serif ugc-text"
                    style={{
                      fontSize: 'clamp(18px, 2vw, 24px)',
                      lineHeight: 1.45,
                      letterSpacing: '-0.02em',
                      fontWeight: 400,
                      margin: '0 0 28px',
                      maxWidth: 680,
                    }}
                  >
                    {craftsman.bio}
                  </p>
                ) : (
                  <p
                    className="serif"
                    style={{
                      fontSize: 'clamp(18px, 2vw, 24px)',
                      lineHeight: 1.45,
                      letterSpacing: '-0.02em',
                      fontWeight: 400,
                      margin: '0 0 28px',
                      opacity: 0.5,
                    }}
                  >
                    {t('craftsmanProfile.noBio') || 'No bio provided yet.'}
                  </p>
                )}

                <div style={{ color: 'var(--accent)', margin: '28px 0' }}>
                  <Ornament />
                </div>

                <Kicker className="mb-3.5">
                  {t('craftsmanProfile.specialtiesKicker') || 'Specialties'}
                </Kicker>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, marginTop: 14 }}>
                  {craftsman.trades.map((trade) => (
                    <span
                      key={trade}
                      style={{
                        padding: '8px 14px',
                        borderRadius: 999,
                        border: '1px solid var(--line-soft)',
                        fontSize: 13,
                      }}
                    >
                      {t(`trades.${TRADE_KEYS[trade]}`)}
                    </span>
                  ))}
                </div>

                {craftsman.availabilityNote && (
                  <>
                    <div style={{ color: 'var(--accent)', margin: '36px 0' }}>
                      <Ornament />
                    </div>
                    <Kicker className="mb-3.5">
                      {t('craftsmanProfile.availabilityNoteKicker') || 'A note on availability'}
                    </Kicker>
                    <p
                      style={{
                        fontSize: 16,
                        lineHeight: 1.65,
                        opacity: 0.8,
                        maxWidth: 620,
                        marginTop: 12,
                      }}
                    >
                      {craftsman.availabilityNote}
                    </p>
                  </>
                )}
              </div>

              {/* Quick facts sidebar — only real data */}
              <div>
                <div
                  style={{
                    background: 'var(--paper-warm)',
                    borderRadius: 14,
                    padding: 28,
                    border: '1px solid var(--line-soft)',
                  }}
                >
                  <Kicker className="mb-[18px]">
                    {t('craftsmanProfile.quickFactsKicker') || 'Quick facts'}
                  </Kicker>
                  {/* Total from the server, not reviews.length — that array now holds
                      only the pages loaded so far. */}
                  <QuickFactsList craftsman={craftsman} reviewCount={craftsman.reviewCount} locale={locale} t={t} />
                </div>
              </div>
              <style>{`
                @media (max-width: 768px) {
                  .about-grid { grid-template-columns: 1fr !important; gap: 24px !important; }
                }
              `}</style>
            </div>
          )}

          {/* --- Past work tab --- */}
          {tab === 'work' && hasPortfolio && (
            <div>
              <Kicker className="mb-6">
                {t('craftsmanProfile.recentWorkKicker') || 'Recent work'}
              </Kicker>
              <div
                style={{
                  display: 'grid',
                  gridTemplateColumns: 'repeat(auto-fill, minmax(260px, 1fr))',
                  gap: 16,
                }}
              >
                {craftsman.portfolioUrls.map((url, i) => (
                  <Reveal key={url + i} delay={(i % 3) * 60}>
                    <a
                      href={imageUrl(url)}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="block"
                    >
                      <Photo
                        label={craftsman.fullName}
                        aspect="1/1"
                        src={imageUrl(url)}
                        style={{ borderRadius: 10, marginBottom: 10 }}
                      />
                      <div
                        className="mono"
                        style={{
                          fontSize: 11,
                          opacity: 0.5,
                          letterSpacing: '0.04em',
                          textTransform: 'uppercase',
                        }}
                      >
                        {(t('craftsmanProfile.workLabel') || 'Project')} {String(i + 1).padStart(2, '0')}
                      </div>
                    </a>
                  </Reveal>
                ))}
              </div>
            </div>
          )}

          {/* --- Reviews tab --- */}
          {tab === 'reviews' && (
            <div>
              {/* Aggregate strip: 88px serif average + histogram */}
              <div
                style={{
                  display: 'flex',
                  alignItems: 'end',
                  gap: 40,
                  marginBottom: 48,
                  flexWrap: 'wrap',
                }}
              >
                <div>
                  <span
                    className="serif"
                    style={{ fontSize: 88, lineHeight: 1, letterSpacing: '-0.03em' }}
                  >
                    {craftsman.averageRating.toFixed(2)}
                  </span>
                  <div style={{ marginTop: 8 }}>
                    <Stars rating={craftsman.averageRating} size={18} />
                  </div>
                  <div style={{ fontSize: 13, opacity: 0.6, marginTop: 8 }}>
                    {craftsman.reviewCount} {t('craftsmen.reviews').toLowerCase()}
                  </div>
                </div>
                <div style={{ flex: 1, minWidth: 240 }}>
                  {histogram.map(({ n, pct }) => (
                    <div
                      key={n}
                      style={{
                        display: 'flex',
                        alignItems: 'center',
                        gap: 10,
                        marginBottom: 6,
                      }}
                    >
                      <span className="mono" style={{ fontSize: 11, width: 12 }}>
                        {n}
                      </span>
                      <div
                        style={{
                          flex: 1,
                          height: 4,
                          background: 'var(--line-soft)',
                          borderRadius: 999,
                        }}
                      >
                        <div
                          style={{
                            width: `${pct}%`,
                            height: '100%',
                            background: 'var(--accent)',
                            borderRadius: 999,
                            transition: 'width 350ms ease-out',
                          }}
                        />
                      </div>
                      <span
                        className="mono"
                        style={{
                          fontSize: 11,
                          opacity: 0.55,
                          width: 32,
                          textAlign: 'right',
                        }}
                      >
                        {pct}%
                      </span>
                    </div>
                  ))}
                </div>
              </div>

              {/* Review quote cards */}
              {reviews.length > 0 ? (
                <div
                  style={{
                    display: 'grid',
                    gridTemplateColumns: 'repeat(auto-fill, minmax(340px, 1fr))',
                    gap: 20,
                    marginBottom: 64,
                  }}
                >
                  {reviews.map((r, i) => (
                    <Reveal key={r.id} delay={(i % 3) * 60}>
                      <div
                        style={{
                          padding: 24,
                          border: '1px solid var(--line-soft)',
                          borderRadius: 12,
                          background: 'var(--paper)',
                        }}
                      >
                        <div
                          style={{
                            display: 'flex',
                            justifyContent: 'space-between',
                            marginBottom: 14,
                            gap: 12,
                          }}
                        >
                          <div>
                            <div style={{ fontWeight: 600, fontSize: 14 }}>
                              {r.reviewerName}
                            </div>
                            <div
                              className="mono"
                              style={{
                                fontSize: 10,
                                opacity: 0.5,
                                letterSpacing: '0.04em',
                                marginTop: 2,
                                textTransform: 'uppercase',
                              }}
                            >
                              {timeAgo(r.createdAt, locale)}
                            </div>
                          </div>
                          <Stars rating={r.rating} size={12} />
                        </div>
                        {r.comment && (
                          <p
                            className="serif ugc-text"
                            style={{
                              fontSize: 19,
                              lineHeight: 1.4,
                              margin: 0,
                              letterSpacing: '-0.005em',
                            }}
                          >
                            &ldquo;{r.comment}&rdquo;
                          </p>
                        )}
                      </div>
                    </Reveal>
                  ))}
                </div>
              ) : (
                <div
                  style={{
                    padding: '60px 0',
                    textAlign: 'center',
                    opacity: 0.55,
                    marginBottom: 64,
                  }}
                  className="mono"
                >
                  {t('craftsmanProfile.noReviewsYet') || 'No reviews yet.'}
                </div>
              )}

              {/* Load more — reviews are paginated 20 at a time */}
              {reviews.length < reviewsTotal && (
                <div style={{ display: 'flex', justifyContent: 'center', marginBottom: 64 }}>
                  <Button
                    variant="secondary"
                    size="md"
                    onClick={() => fetchReviews(reviewsPage + 1)}
                    loading={reviewsLoadingMore}
                    disabled={reviewsLoadingMore}
                  >
                    {t('craftsmen.loadMore')}
                  </Button>
                </div>
              )}

              {/* Review form — customers only */}
              {user && user.role === UserRole.Customer && (
                <div
                  style={{
                    padding: 28,
                    border: '1px solid var(--line-soft)',
                    borderRadius: 14,
                    background: 'var(--paper-warm)',
                    maxWidth: 680,
                  }}
                >
                  <Kicker className="mb-4">
                    {t('craftsmanProfile.leaveReview')}
                  </Kicker>

                  {reviewSuccess ? (
                    <p
                      className="mono"
                      style={{
                        fontSize: 12,
                        color: 'var(--accent)',
                        marginTop: 8,
                      }}
                    >
                      {t('craftsmanProfile.reviewSuccess')}
                    </p>
                  ) : (
                    <form
                      onSubmit={handleReviewSubmit}
                      className="flex flex-col gap-4"
                      style={{ marginTop: 16 }}
                    >
                      {reviewError && (
                        <div
                          className="mono"
                          style={{ fontSize: 12, color: '#D95B5B' }}
                        >
                          {reviewError}
                        </div>
                      )}

                      <div>
                        <label
                          className="mono"
                          style={{
                            display: 'block',
                            fontSize: 11,
                            opacity: 0.65,
                            letterSpacing: '0.08em',
                            textTransform: 'uppercase',
                            marginBottom: 10,
                          }}
                        >
                          {t('craftsmanProfile.ratingLabel')}
                        </label>
                        <InteractiveStars
                          rating={reviewRating}
                          onRate={setReviewRating}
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
                </div>
              )}
            </div>
          )}

          {/* --- Availability tab --- */}
          {tab === 'availability' && hasAvailability && (
            <div>
              <Kicker className="mb-6">
                {t('craftsmanProfile.thisWeekKicker') || 'This week'}
              </Kicker>
              <div
                className="avail-grid"
                style={{
                  display: 'grid',
                  gridTemplateColumns: 'repeat(7, 1fr)',
                  gap: 10,
                }}
              >
                {slotsPerDay.map(({ dow, count }) => (
                  <div
                    key={dow}
                    style={{
                      padding: 18,
                      borderRadius: 12,
                      border: '1px solid var(--line-soft)',
                      background: count === 0 ? 'rgba(14,14,14,0.04)' : 'var(--paper)',
                      textAlign: 'center',
                    }}
                  >
                    <div
                      className="mono"
                      style={{
                        fontSize: 10,
                        opacity: 0.55,
                        textTransform: 'uppercase',
                        letterSpacing: '0.08em',
                        marginBottom: 10,
                      }}
                    >
                      {dayLabels[dow]}
                    </div>
                    <div
                      className="serif"
                      style={{
                        fontSize: 36,
                        lineHeight: 1,
                        color: count === 0 ? 'inherit' : 'var(--accent)',
                        opacity: count === 0 ? 0.3 : 1,
                      }}
                    >
                      {count}
                    </div>
                    <div style={{ fontSize: 11, opacity: 0.55, marginTop: 6 }}>
                      {count === 0
                        ? t('craftsmanProfile.slotsBooked') || 'booked'
                        : count === 1
                        ? t('craftsmanProfile.slotSingular') || 'slot'
                        : t('craftsmanProfile.slotsPlural') || 'slots'}
                    </div>
                  </div>
                ))}
              </div>
              <style>{`
                @media (max-width: 560px) {
                  .avail-grid { grid-template-columns: repeat(4, 1fr) !important; }
                }
                @media (max-width: 400px) {
                  .avail-grid { grid-template-columns: repeat(3, 1fr) !important; }
                }
              `}</style>

              {/* Time-range detail list */}
              <div style={{ marginTop: 40 }}>
                <Kicker className="mb-4">
                  {t('craftsmanProfile.scheduleKicker') || 'Schedule'}
                </Kicker>
                <div
                  style={{
                    display: 'grid',
                    gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))',
                    gap: 8,
                  }}
                >
                  {slots.map((s, i) => (
                    <div
                      key={i}
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        padding: '12px 18px',
                        border: '1px solid var(--line-soft)',
                        borderRadius: 10,
                        fontSize: 14,
                      }}
                    >
                      <span style={{ fontWeight: 500 }}>{dayLabels[s.dayOfWeek]}</span>
                      <span className="mono" style={{ opacity: 0.7 }}>
                        {s.startTime}&ndash;{s.endTime}
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          )}
        </div>
      </section>

      {/* ===== Booking modal — unchanged ===== */}
      <BookingForm
        craftsman={craftsman}
        isOpen={bookingOpen}
        onClose={() => setBookingOpen(false)}
      />
    </div>
  );
}

// ============================================================================
// Helpers
// ============================================================================

/** Consistent pill styling for hero badges (verified, available, city). */
function chipBadge(): React.CSSProperties {
  return {
    display: 'inline-flex',
    alignItems: 'center',
    gap: 6,
    padding: '6px 12px',
    borderRadius: 999,
    border: '1px solid var(--line-soft)',
    fontSize: 11,
    fontWeight: 500,
    background: 'var(--paper)',
  };
}

/**
 * Quick-facts list. Only real <see cref="CraftsmanProfile"/> data — nothing
 * invented. Each row is a mono-styled key/value split pair.
 */
function QuickFactsList({
  craftsman,
  reviewCount,
  locale,
  t,
}: {
  craftsman: CraftsmanProfile;
  reviewCount: number;
  locale: 'ka' | 'en' | 'ru';
  t: (key: string) => string;
}) {
  void locale; // reserved for future locale-specific formatting

  const facts: Array<[string, string | number]> = [
    [t('craftsmanProfile.factTrades') || 'Trades', craftsman.trades.length],
    [
      t('craftsmanProfile.factVerified') || 'Verified',
      craftsman.isVerified ? '✓' : '—',
    ],
    [
      t('craftsmanProfile.factAvailable') || 'Available',
      craftsman.isAvailable
        ? t('craftsmanProfile.available')
        : t('craftsmanProfile.notAvailable'),
    ],
    [t('craftsmanProfile.factReviews') || 'Reviews', reviewCount],
  ];

  if (craftsman.portfolioUrls?.length) {
    facts.push([
      t('craftsmanProfile.factPortfolio') || 'Portfolio',
      craftsman.portfolioUrls.length,
    ]);
  }

  if (craftsman.mapPresenceMode && craftsman.mapPresenceMode !== 'Off') {
    facts.push([
      t('craftsmanProfile.factMap') || 'On the map',
      craftsman.mapPresenceMode === 'Live'
        ? t('map.liveNow') || 'Online now'
        : t('map.atWorkshop') || 'At workshop',
    ]);
  }

  return (
    <>
      {facts.map(([k, v], i) => (
        <div
          key={String(k)}
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            padding: '12px 0',
            borderTop: i > 0 ? '1px solid var(--line-soft)' : 'none',
            fontSize: 14,
            gap: 16,
          }}
        >
          <span style={{ opacity: 0.65 }}>{k}</span>
          <span className="mono" style={{ fontWeight: 500 }}>
            {v}
          </span>
        </div>
      ))}
    </>
  );
}

/**
 * Interactive 5-star input. Click to set rating. Shares the accent/dimmed
 * visual language with <see cref="Stars"/> but wires a click handler onto
 * each glyph. Small enough to live here rather than a shared primitive.
 */
function InteractiveStars({
  rating,
  onRate,
}: {
  rating: number;
  onRate: (n: number) => void;
}) {
  return (
    <div className="inline-flex gap-1">
      {[1, 2, 3, 4, 5].map((i) => {
        const filled = i <= rating;
        return (
          <button
            key={i}
            type="button"
            onClick={() => onRate(i)}
            aria-label={`${i} ${i === 1 ? 'star' : 'stars'}`}
            style={{
              background: 'transparent',
              border: 'none',
              padding: 4,
              cursor: 'pointer',
              lineHeight: 0,
            }}
          >
            <svg
              width="28"
              height="28"
              viewBox="0 0 24 24"
              fill={filled ? 'var(--accent)' : 'currentColor'}
              opacity={filled ? 1 : 0.2}
              style={{ transition: 'fill 120ms, opacity 120ms' }}
            >
              <path d="M12 2l3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01L12 2z" />
            </svg>
          </button>
        );
      })}
    </div>
  );
}
