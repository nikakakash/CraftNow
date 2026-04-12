'use client';

import { useState } from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { getInitials, imageUrl } from '@/lib/utils';
import { LanguageToggle } from '@/components/ui/LanguageToggle';
import { useChat } from '@/lib/chat-context';
import { MobileMenu } from './MobileMenu';

export function Navbar() {
  const pathname = usePathname();
  const { user, logout } = useAuth();
  const { t } = useLanguage();
  const { unreadCount } = useChat();
  const [mobileOpen, setMobileOpen] = useState(false);

  // Hide navbar on admin pages (admin has its own layout)
  if (pathname.startsWith('/admin')) return null;

  const NAV_LINKS = [
    { href: '/', label: t('nav.home') },
    { href: '/services', label: t('nav.services') },
    { href: '/craftsmen', label: t('nav.craftsmen') },
    { href: '/jobs', label: t('nav.jobs') },
  ];

  return (
    <>
      <nav className="fixed top-0 left-0 right-0 z-40 bg-navy-900/80 backdrop-blur-lg border-b border-white/5">
        <div className="px-4 md:px-8 py-3 flex items-center justify-between">
          {/* Left: Logo */}
          <Link href="/" className="gradient-text font-extrabold text-xl">
            CraftNow
          </Link>

          {/* Center: Nav links (desktop) */}
          <div className="hidden md:flex items-center gap-6">
            {NAV_LINKS.map((link) => {
              const isActive = pathname === link.href;
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  className={`relative text-sm font-medium transition-colors duration-200 ${
                    isActive
                      ? 'text-amber-400'
                      : 'text-slate-400 hover:text-white'
                  }`}
                >
                  {link.label}
                  {isActive && (
                    <span className="absolute -bottom-1 left-0 right-0 h-0.5 bg-amber-400 rounded-full" />
                  )}
                </Link>
              );
            })}
            {user && (
              <Link
                href="/favorites"
                className={`relative text-sm font-medium transition-colors duration-200 ${
                  pathname === '/favorites'
                    ? 'text-amber-400'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                {t('nav.favoritesWithHeart')}
                {pathname === '/favorites' && (
                  <span className="absolute -bottom-1 left-0 right-0 h-0.5 bg-amber-400 rounded-full" />
                )}
              </Link>
            )}
          </div>

          {/* Right: Auth controls */}
          <div className="flex items-center gap-3">
            <LanguageToggle />
            {user && (
              <Link href="/messages" className="relative p-2 text-slate-400 hover:text-white transition-colors hidden md:inline-flex">
                <svg xmlns="http://www.w3.org/2000/svg" className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
                </svg>
                {unreadCount > 0 && (
                  <span className="absolute -top-0.5 -right-0.5 w-4 h-4 bg-red-500 rounded-full text-[10px] font-bold text-white flex items-center justify-center">
                    {unreadCount > 9 ? '9+' : unreadCount}
                  </span>
                )}
              </Link>
            )}
            {user ? (
              <>
                <div className="hidden md:flex items-center gap-3">
                  {user.profilePhotoUrl ? (
                    <img src={imageUrl(user.profilePhotoUrl)} alt="" className="w-8 h-8 rounded-full object-cover" />
                  ) : (
                    <div className="w-8 h-8 rounded-full bg-amber-500 flex items-center justify-center text-navy-900 text-xs font-bold">
                      {getInitials(user.fullName)}
                    </div>
                  )}
                  <Link
                    href="/dashboard"
                    className="text-sm text-slate-400 hover:text-white transition-colors"
                  >
                    {t('nav.dashboard')}
                  </Link>
                  <Link
                    href="/settings"
                    className="text-sm text-slate-400 hover:text-white transition-colors"
                  >
                    {t('nav.settings')}
                  </Link>
                  <button
                    onClick={logout}
                    className="text-sm text-slate-400 hover:text-white transition-colors"
                  >
                    {t('nav.logout')}
                  </button>
                </div>
              </>
            ) : (
              <div className="hidden md:flex items-center gap-3">
                <Link
                  href="/auth/login"
                  className="text-sm text-slate-400 hover:text-white transition-colors"
                >
                  {t('nav.login')}
                </Link>
                <Link
                  href="/auth/register"
                  className="px-4 py-1.5 bg-amber-500 hover:bg-amber-400 text-navy-900 text-sm font-semibold rounded-lg transition-colors"
                >
                  {t('nav.register')}
                </Link>
              </div>
            )}

            {/* Mobile hamburger */}
            <button
              onClick={() => setMobileOpen(true)}
              className="md:hidden flex flex-col gap-1.5 p-1"
              aria-label="Open menu"
            >
              <span className="block w-6 h-0.5 bg-slate-400" />
              <span className="block w-6 h-0.5 bg-slate-400" />
              <span className="block w-6 h-0.5 bg-slate-400" />
            </button>
          </div>
        </div>
      </nav>

      <MobileMenu isOpen={mobileOpen} onClose={() => setMobileOpen(false)} />
    </>
  );
}
