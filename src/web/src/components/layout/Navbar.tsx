'use client';

import { useState } from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { getInitials } from '@/lib/utils';
import { MobileMenu } from './MobileMenu';

const NAV_LINKS = [
  { href: '/', label: 'მთავარი' },
  { href: '/craftsmen', label: 'ხელოსნები' },
  { href: '/jobs', label: 'სამუშაოები' },
];

export function Navbar() {
  const pathname = usePathname();
  const { user, logout } = useAuth();
  const [mobileOpen, setMobileOpen] = useState(false);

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
                {'\u2764\uFE0F \u10E0\u10E9\u10D4\u10E3\u10DA\u10D4\u10D1\u10D8'}
                {pathname === '/favorites' && (
                  <span className="absolute -bottom-1 left-0 right-0 h-0.5 bg-amber-400 rounded-full" />
                )}
              </Link>
            )}
          </div>

          {/* Right: Auth controls */}
          <div className="flex items-center gap-3">
            {user ? (
              <>
                <div className="hidden md:flex items-center gap-3">
                  <div className="w-8 h-8 rounded-full bg-amber-500 flex items-center justify-center text-navy-900 text-xs font-bold">
                    {getInitials(user.fullName)}
                  </div>
                  <Link
                    href="/dashboard"
                    className="text-sm text-slate-400 hover:text-white transition-colors"
                  >
                    {'\u10E9\u10D4\u10DB\u10D8 \u10DE\u10D0\u10DC\u10D4\u10DA\u10D8'}
                  </Link>
                  <Link
                    href="/settings"
                    className="text-sm text-slate-400 hover:text-white transition-colors"
                  >
                    {'\u10DE\u10D0\u10E0\u10D0\u10DB\u10D4\u10E2\u10E0\u10D4\u10D1\u10D8'}
                  </Link>
                  <button
                    onClick={logout}
                    className="text-sm text-slate-400 hover:text-white transition-colors"
                  >
                    {'\u10D2\u10D0\u10E1\u10D5\u10DA\u10D0'}
                  </button>
                </div>
              </>
            ) : (
              <div className="hidden md:flex items-center gap-3">
                <Link
                  href="/auth/login"
                  className="text-sm text-slate-400 hover:text-white transition-colors"
                >
                  შესვლა
                </Link>
                <Link
                  href="/auth/register"
                  className="px-4 py-1.5 bg-amber-500 hover:bg-amber-400 text-navy-900 text-sm font-semibold rounded-lg transition-colors"
                >
                  რეგისტრაცია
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
