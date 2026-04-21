'use client';

import { useEffect, useState } from 'react';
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
import { MessageSquare, Menu, Heart, Sun, Moon } from 'lucide-react';
import { useTheme } from '@/lib/theme-context';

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
  const { theme, toggleTheme } = useTheme();

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 20);
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => window.removeEventListener('scroll', onScroll);
  }, []);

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
          background: scrolled ? 'rgba(244, 239, 230, 0.82)' : 'transparent',
          backdropFilter: scrolled ? 'blur(14px)' : 'none',
          WebkitBackdropFilter: scrolled ? 'blur(14px)' : 'none',
          borderBottom: `1px solid ${scrolled ? 'var(--line-soft)' : 'transparent'}`,
        }}
      >
        <div className="container flex items-center justify-between" style={{ padding: '16px 28px' }}>
          {/* Logo — serif italic "Craft" + sans "Now" + accent dot */}
          <Link
            href="/"
            className="flex items-baseline gap-1.5 no-underline"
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
                className="marker-link inline-flex items-center gap-1.5 text-[13px] font-medium tracking-[-0.005em]"
                style={{
                  color: 'var(--ink)',
                  opacity: pathname === '/favorites' ? 1 : 0.75,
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
              <div className="hidden md:flex items-center gap-3.5">
                {user.profilePhotoUrl ? (
                  /* eslint-disable-next-line @next/next/no-img-element */
                  <img
                    src={imageUrl(user.profilePhotoUrl)}
                    alt=""
                    className="w-7 h-7 rounded-full object-cover"
                  />
                ) : (
                  <div
                    className="w-7 h-7 rounded-full flex items-center justify-center text-[11px] font-semibold"
                    style={{ background: 'var(--accent)', color: '#fff' }}
                  >
                    {getInitials(user.fullName)}
                  </div>
                )}
                <Link
                  href="/dashboard"
                  className="marker-link text-[13px] transition-opacity"
                  style={{ color: 'var(--ink)', opacity: 0.75 }}
                >
                  {t('nav.dashboard')}
                </Link>
                <Link
                  href="/settings"
                  className="marker-link text-[13px] transition-opacity"
                  style={{ color: 'var(--ink)', opacity: 0.75 }}
                >
                  {t('nav.settings')}
                </Link>
                <button
                  onClick={logout}
                  className="marker-link text-[13px] transition-opacity bg-transparent border-none cursor-pointer font-inherit"
                  style={{ color: 'var(--ink)', opacity: 0.75 }}
                >
                  {t('nav.logout')}
                </button>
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
    </>
  );
}
