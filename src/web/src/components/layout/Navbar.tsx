'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { getInitials, imageUrl } from '@/lib/utils';
import { LanguageToggle } from '@/components/ui/LanguageToggle';
import { useChat } from '@/lib/chat-context';
import { MobileMenu } from './MobileMenu';
import { NotificationBell } from './NotificationBell';
import { PresenceToggle } from './PresenceToggle';
import { MessageSquare, Menu, Heart, Sun, Moon, Coins } from 'lucide-react';
import { useTheme } from '@/lib/theme-context';
import { api } from '@/lib/api';
import { UserRole } from '@/lib/types';
import { CreditPurchaseModal } from '@/components/credits/CreditPurchaseModal';
import { CoinsModal } from '@/components/credits/CoinsModal';

/**
 * Editorial navbar. Transparent over the hero at scroll=0; when scrolled past
 * 20px, fades in a paper-tinted backdrop with hairline border. Logged-in
 * controls (NotificationBell, PresenceToggle, chat, avatar+links) are all
 * preserved — just restyled to the new visual vocabulary per redesign
 * decision #4.
 */
export function Navbar() {
  const pathname = usePathname();
  const { user, logout } = useAuth();
  const { t } = useLanguage();
  const { unreadCount } = useChat();
  const [mobileOpen, setMobileOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);
  const [userMenuOpen, setUserMenuOpen] = useState(false);
  const userMenuRef = useRef<HTMLDivElement | null>(null);
  const { theme, toggleTheme } = useTheme();
  const [creditBalance, setCreditBalance] = useState<number | null>(null);
  const [freeStage, setFreeStage] = useState(false);
  // Cheapest and dearest accept, for the coins explainer's "X–Y coins" range.
  const [baseAcceptCost, setBaseAcceptCost] = useState(0);
  const [maxAcceptCost, setMaxAcceptCost] = useState(0);
  const [showCreditModal, setShowCreditModal] = useState(false);
  const [showCoinsModal, setShowCoinsModal] = useState(false);
  const isCraftsman = user?.role === UserRole.Craftsman;

  // Fetch coin balance for craftsmen
  const fetchBalance = useCallback(() => {
    if (!isCraftsman) return;
    api.credits.balance().then((b) => {
      setCreditBalance(b.balance);
      setFreeStage(!!b.freeStage);
      if (b.baseAcceptCost != null) setBaseAcceptCost(b.baseAcceptCost);
      if (b.maxAcceptCost != null) setMaxAcceptCost(b.maxAcceptCost);
    }).catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });
  }, [isCraftsman]);

  useEffect(() => {
    fetchBalance();
  }, [fetchBalance]);

  // Refresh balance when credits are purchased or spent elsewhere
  useEffect(() => {
    if (!isCraftsman) return;
    const handler = () => fetchBalance();
    window.addEventListener('credits-updated', handler);
    return () => window.removeEventListener('credits-updated', handler);
  }, [isCraftsman, fetchBalance]);

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 20);
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => window.removeEventListener('scroll', onScroll);
  }, []);

  // Close the user dropdown when the viewer clicks outside of it or presses
  // Escape. Also auto-closes on route change (handled by the pathname effect
  // below) so returning from Dashboard back to Home doesn't leave the menu open.
  useEffect(() => {
    if (!userMenuOpen) return;
    const onDown = (e: MouseEvent) => {
      if (userMenuRef.current && !userMenuRef.current.contains(e.target as Node)) {
        setUserMenuOpen(false);
      }
    };
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setUserMenuOpen(false);
    };
    document.addEventListener('mousedown', onDown);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('mousedown', onDown);
      document.removeEventListener('keydown', onKey);
    };
  }, [userMenuOpen]);

  useEffect(() => {
    setUserMenuOpen(false);
  }, [pathname]);

  // Admin panel has its own chrome — don't stack navs.
  if (pathname.startsWith('/admin')) return null;

  const NAV_LINKS = [
    { href: '/', label: t('nav.home') },
    { href: '/services', label: t('nav.services') },
    { href: '/craftsmen', label: t('nav.craftsmen') },
    { href: '/jobs', label: t('nav.jobs') },
  ];

  return (
    <>
      <header
        className="fixed top-0 left-0 right-0 z-40 transition-all duration-300"
        style={{
          // --navbar-bg swaps per theme (paper tint in light, ink tint in dark).
          // See globals.css for why a high alpha (0.88) matters — the nav has
          // to stay readable over the home page's inverted "How it works"
          // patch, which flips to the opposite tone from the rest of the page.
          background: scrolled ? 'var(--navbar-bg)' : 'transparent',
          backdropFilter: scrolled ? 'blur(14px)' : 'none',
          WebkitBackdropFilter: scrolled ? 'blur(14px)' : 'none',
          borderBottom: `1px solid ${scrolled ? 'var(--line-soft)' : 'transparent'}`,
        }}
      >
        <div className="container flex items-center justify-between" style={{ padding: '16px clamp(18px, 3vw, 28px)' }}>
          {/* Logo — serif italic "Craft" + sans "Now" + accent dot */}
          <Link
            href="/"
            aria-label="CraftNow"
            className="flex items-baseline no-underline"
            style={{ color: 'var(--ink)' }}
          >
            <span className="serif italic leading-none" style={{ fontSize: 26 }}>
              Craft
            </span>
            <span className="font-semibold leading-none" style={{ fontSize: 14, letterSpacing: '-0.01em' }}>
              Now
            </span>
            <span
              className="inline-block rounded-full ml-0.5"
              style={{ width: 5, height: 5, background: 'var(--accent)' }}
            />
          </Link>

          {/* Center nav — marker-link underline effect on hover */}
          <nav className="hidden md:flex items-center gap-7">
            {NAV_LINKS.map((link) => {
              const isActive = pathname === link.href || (link.href !== '/' && pathname.startsWith(link.href));
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  className="marker-link text-[13px] font-medium tracking-[-0.005em] transition-opacity"
                  style={{
                    color: 'var(--ink)',
                    opacity: isActive ? 1 : 0.75,
                  }}
                >
                  {link.label}
                </Link>
              );
            })}
            {user && (
              <Link
                href="/favorites"
                className="marker-link text-[13px] font-medium tracking-[-0.005em]"
                // Inline style forces `display: inline-flex` over the
                // `.marker-link { display: inline-block }` rule in globals.css.
                // Without this override, Tailwind's preflight `svg { display: block }`
                // pushes "Favorites" to a new line beneath the heart icon.
                style={{
                  color: 'var(--ink)',
                  opacity: pathname === '/favorites' ? 1 : 0.75,
                  display: 'inline-flex',
                  alignItems: 'center',
                  gap: 6,
                }}
              >
                <Heart className="w-3.5 h-3.5" />
                {t('nav.favorites')}
              </Link>
            )}
          </nav>

          {/* Right — controls */}
          <div className="flex items-center gap-3">
            <button
              onClick={toggleTheme}
              className="p-1.5 transition-opacity hover:opacity-60"
              style={{ color: 'var(--ink)' }}
              aria-label="Toggle theme"
            >
              {theme === 'light' ? <Moon className="w-4 h-4" /> : <Sun className="w-4 h-4" />}
            </button>

            <LanguageToggle />

            {/* Coin balance pill for craftsmen — always shown, click to learn what coins are. */}
            {isCraftsman && (
              <button
                onClick={() => setShowCoinsModal(true)}
                className="flex items-center gap-1.5 rounded-full px-3 py-1.5 text-[13px] font-semibold cursor-pointer transition-opacity hover:opacity-85"
                style={{
                  color: '#fff',
                  background: 'var(--accent)',
                }}
                title={t('credits.coinsTitle')}
                aria-label={`${creditBalance ?? ''} ${t('credits.balance')}`}
              >
                <Coins className="w-3.5 h-3.5" />
                {creditBalance ?? '·'}
              </button>
            )}

            {user && <PresenceToggle />}
            {user && <NotificationBell />}

            {user && (
              <Link
                href="/messages"
                className="relative p-1.5 transition-opacity hover:opacity-60 hidden md:inline-flex"
                style={{ color: 'var(--ink)' }}
                aria-label="Messages"
              >
                <MessageSquare className="w-4 h-4" />
                {unreadCount > 0 && (
                  <span
                    className="absolute top-0 right-0 w-2.5 h-2.5 rounded-full border"
                    style={{
                      background: 'var(--accent)',
                      borderColor: 'var(--paper)',
                    }}
                  />
                )}
              </Link>
            )}

            {user ? (
              /* Avatar-click dropdown. Collapses three Georgian nav labels
                 (ჩემი პანელი / პარამეტრები / გასვლა) into a single pill so the
                 navbar doesn't cramp at wider locales. Click-outside + Escape
                 dismiss; route changes auto-close it. */
              <div ref={userMenuRef} className="hidden md:block relative">
                <button
                  type="button"
                  onClick={() => setUserMenuOpen((v) => !v)}
                  className="flex items-center rounded-full transition-opacity hover:opacity-80 cursor-pointer border-0 bg-transparent p-0"
                  aria-haspopup="menu"
                  aria-expanded={userMenuOpen}
                  aria-label={t('nav.dashboard')}
                >
                  {user.profilePhotoUrl ? (
                    /* eslint-disable-next-line @next/next/no-img-element */
                    <img
                      src={imageUrl(user.profilePhotoUrl)}
                      alt=""
                      className="w-8 h-8 rounded-full object-cover"
                      style={{ border: '1px solid var(--line-soft)' }}
                    />
                  ) : (
                    <div
                      className="w-8 h-8 rounded-full flex items-center justify-center text-[11px] font-semibold"
                      style={{ background: 'var(--accent)', color: '#fff' }}
                      // L10 a11y: initials avatar parity with the <img> branch
                      // so screen readers announce it as an image.
                      role="img"
                      aria-label={user.fullName}
                    >
                      {getInitials(user.fullName)}
                    </div>
                  )}
                </button>

                {userMenuOpen && (
                  <div
                    role="menu"
                    className="absolute right-0 mt-2 min-w-[200px] max-w-[calc(100vw-32px)] rounded-[14px] overflow-hidden"
                    style={{
                      background: 'var(--paper)',
                      border: '1px solid var(--line-soft)',
                      boxShadow: '0 12px 28px -16px rgba(14, 14, 14, 0.25)',
                    }}
                  >
                    {/* Header — name + role/email, gives the menu an identity
                        anchor so it doesn't feel like a naked action list. */}
                    <div
                      className="px-4 py-3"
                      style={{ borderBottom: '1px solid var(--line-soft)' }}
                    >
                      <div className="text-[13px] font-medium truncate" style={{ color: 'var(--ink)' }}>
                        {user.fullName}
                      </div>
                      {user.email && (
                        <div className="font-mono text-[10px] mt-1 opacity-55 truncate">
                          {user.email}
                        </div>
                      )}
                    </div>

                    <Link
                      href="/dashboard"
                      role="menuitem"
                      onClick={() => setUserMenuOpen(false)}
                      className="block px-4 py-2.5 text-[13px] transition-colors hover:bg-[rgba(14,14,14,0.04)]"
                      style={{ color: 'var(--ink)' }}
                    >
                      {t('nav.dashboard')}
                    </Link>
                    <Link
                      href="/settings"
                      role="menuitem"
                      onClick={() => setUserMenuOpen(false)}
                      className="block px-4 py-2.5 text-[13px] transition-colors hover:bg-[rgba(14,14,14,0.04)]"
                      style={{ color: 'var(--ink)' }}
                    >
                      {t('nav.settings')}
                    </Link>
                    <button
                      type="button"
                      role="menuitem"
                      onClick={() => {
                        setUserMenuOpen(false);
                        logout();
                      }}
                      className="block w-full text-left px-4 py-2.5 text-[13px] transition-colors hover:bg-[rgba(14,14,14,0.04)] bg-transparent border-0 cursor-pointer font-inherit"
                      style={{
                        color: 'var(--ink)',
                        borderTop: '1px solid var(--line-soft)',
                      }}
                    >
                      {t('nav.logout')}
                    </button>
                  </div>
                )}
              </div>
            ) : (
              <div className="hidden md:flex items-center gap-2">
                <Link href="/auth/login" className="btn btn-ghost" style={{ fontSize: 13 }}>
                  {t('nav.login')}
                </Link>
                <Link
                  href="/auth/register"
                  className="btn btn-primary"
                  style={{ fontSize: 13, padding: '10px 18px' }}
                >
                  {t('nav.register')}
                </Link>
              </div>
            )}

            {/* Mobile hamburger */}
            <button
              onClick={() => setMobileOpen(true)}
              className="md:hidden p-1 transition-opacity hover:opacity-60"
              style={{ color: 'var(--ink)' }}
              aria-label="Open menu"
            >
              <Menu className="w-6 h-6" />
            </button>
          </div>
        </div>
      </header>

      <MobileMenu isOpen={mobileOpen} onClose={() => setMobileOpen(false)} />

      {/* Coins explainer (opened from the navbar balance pill) */}
      <CoinsModal
        isOpen={showCoinsModal}
        onClose={() => setShowCoinsModal(false)}
        balance={creditBalance}
        minAcceptCost={baseAcceptCost}
        maxAcceptCost={maxAcceptCost}
        onBuy={() => { setShowCoinsModal(false); setShowCreditModal(true); }}
      />

      {/* Coin purchase modal */}
      <CreditPurchaseModal
        isOpen={showCreditModal}
        onClose={() => setShowCreditModal(false)}
      />
    </>
  );
}
