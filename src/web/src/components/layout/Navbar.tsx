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
import { NotificationBell } from './NotificationBell';
import { PresenceToggle } from './PresenceToggle';
import { MessageSquare, Menu, Heart, Sun, Moon } from 'lucide-react';
import { useTheme } from '@/lib/theme-context';

export function Navbar() {
  const pathname = usePathname();
  const { user, logout } = useAuth();
  const { t } = useLanguage();
  const { unreadCount } = useChat();
  const [mobileOpen, setMobileOpen] = useState(false);
  const { theme, toggleTheme } = useTheme();

  if (pathname.startsWith('/admin')) return null;

  const NAV_LINKS = [
    { href: '/', label: t('nav.home') },
    { href: '/services', label: t('nav.services') },
    { href: '/craftsmen', label: t('nav.craftsmen') },
    { href: '/jobs', label: t('nav.jobs') },
  ];

  return (
    <>
      <nav className="fixed top-0 left-0 right-0 z-40 bg-stone-900">
        <div className="px-4 md:px-8 py-3 flex items-center justify-between">
          {/* Logo */}
          <Link href="/" className="flex items-center gap-2">
            <div className="w-8 h-8 bg-amber-500 rounded-lg flex items-center justify-center text-stone-900 font-extrabold text-sm">C</div>
            <span className="font-bold text-white text-base">CraftNow</span>
          </Link>

          {/* Nav links (desktop) */}
          <div className="hidden md:flex items-center gap-6">
            {NAV_LINKS.map((link) => {
              const isActive = pathname === link.href;
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  className={`text-sm font-medium transition-colors duration-200 ${
                    isActive ? 'text-amber-500' : 'text-stone-400 hover:text-white'
                  }`}
                >
                  {link.label}
                </Link>
              );
            })}
            {user && (
              <Link
                href="/favorites"
                className={`text-sm font-medium transition-colors duration-200 flex items-center gap-1 ${
                  pathname === '/favorites' ? 'text-amber-500' : 'text-stone-400 hover:text-white'
                }`}
              >
                <Heart className="w-3.5 h-3.5" />
                {t('nav.favorites')}
              </Link>
            )}
          </div>

          {/* Right: controls */}
          <div className="flex items-center gap-3">
            <button
              onClick={toggleTheme}
              className="p-1.5 text-stone-400 hover:text-white transition-colors"
              aria-label="Toggle theme"
            >
              {theme === 'light' ? <Moon className="w-4 h-4" /> : <Sun className="w-4 h-4" />}
            </button>
            <LanguageToggle />
            {user && <PresenceToggle />}
            {user && <NotificationBell />}
            {user && (
              <Link href="/messages" className="relative p-2 text-stone-400 hover:text-white transition-colors hidden md:inline-flex">
                <MessageSquare className="w-5 h-5" />
                {unreadCount > 0 && (
                  <span className="absolute top-0.5 right-0.5 w-3 h-3 bg-red-500 rounded-full border-2 border-stone-900" />
                )}
              </Link>
            )}
            {user ? (
              <div className="hidden md:flex items-center gap-3">
                {user.profilePhotoUrl ? (
                  <img src={imageUrl(user.profilePhotoUrl)} alt="" className="w-8 h-8 rounded-full object-cover" />
                ) : (
                  <div className="w-8 h-8 rounded-full bg-amber-500 flex items-center justify-center text-stone-900 text-xs font-bold">
                    {getInitials(user.fullName)}
                  </div>
                )}
                <Link href="/dashboard" className="text-sm text-stone-400 hover:text-white transition-colors">
                  {t('nav.dashboard')}
                </Link>
                <Link href="/settings" className="text-sm text-stone-400 hover:text-white transition-colors">
                  {t('nav.settings')}
                </Link>
                <button onClick={logout} className="text-sm text-stone-400 hover:text-white transition-colors">
                  {t('nav.logout')}
                </button>
              </div>
            ) : (
              <div className="hidden md:flex items-center gap-3">
                <Link href="/auth/login" className="text-sm text-stone-300 hover:text-white transition-colors">
                  {t('nav.login')}
                </Link>
                <Link
                  href="/auth/register"
                  className="px-4 py-1.5 bg-amber-500 hover:bg-amber-600 text-stone-900 text-sm font-semibold rounded-lg transition-colors"
                >
                  {t('nav.register')}
                </Link>
              </div>
            )}

            {/* Mobile hamburger */}
            <button
              onClick={() => setMobileOpen(true)}
              className="md:hidden p-1 text-stone-400 hover:text-white"
              aria-label="Open menu"
            >
              <Menu className="w-6 h-6" />
            </button>
          </div>
        </div>
      </nav>

      <MobileMenu isOpen={mobileOpen} onClose={() => setMobileOpen(false)} />
    </>
  );
}
