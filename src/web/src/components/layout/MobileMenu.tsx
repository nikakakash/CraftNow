'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { getInitials } from '@/lib/utils';

const NAV_LINKS = [
  { href: '/', label: 'მთავარი' },
  { href: '/craftsmen', label: 'ხელოსნები' },
  { href: '/jobs', label: 'სამუშაოები' },
];

interface MobileMenuProps {
  isOpen: boolean;
  onClose: () => void;
}

export function MobileMenu({ isOpen, onClose }: MobileMenuProps) {
  const pathname = usePathname();
  const { user, logout } = useAuth();

  return (
    <div
      className={`fixed inset-0 z-50 ${isOpen ? 'pointer-events-auto' : 'pointer-events-none'}`}
    >
      {/* Backdrop */}
      <div
        className={`absolute inset-0 bg-black/60 backdrop-blur-sm transition-opacity duration-300 ${
          isOpen ? 'opacity-100' : 'opacity-0'
        }`}
        onClick={onClose}
      />

      {/* Menu panel */}
      <div
        className={`absolute right-0 top-0 h-full w-72 bg-navy-800 border-l border-white/10 p-6 transform transition-transform duration-300 ${
          isOpen ? 'translate-x-0' : 'translate-x-full'
        }`}
      >
        {/* Close button */}
        <button
          onClick={onClose}
          className="absolute top-4 right-4 text-slate-400 hover:text-white transition-colors"
          aria-label="Close menu"
        >
          <svg
            xmlns="http://www.w3.org/2000/svg"
            className="h-6 w-6"
            fill="none"
            viewBox="0 0 24 24"
            stroke="currentColor"
          >
            <path
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeWidth={2}
              d="M6 18L18 6M6 6l12 12"
            />
          </svg>
        </button>

        {/* Nav links */}
        <nav className="mt-12 flex flex-col gap-4">
          {NAV_LINKS.map((link) => {
            const isActive = pathname === link.href;
            return (
              <Link
                key={link.href}
                href={link.href}
                onClick={onClose}
                className={`text-lg font-medium transition-colors ${
                  isActive ? 'text-amber-400' : 'text-slate-400 hover:text-white'
                }`}
              >
                {link.label}
              </Link>
            );
          })}
        </nav>

        {/* Auth section */}
        <div className="mt-8 pt-6 border-t border-white/10">
          {user ? (
            <div className="flex flex-col gap-4">
              <div className="flex items-center gap-3">
                <div className="w-10 h-10 rounded-full bg-amber-500 flex items-center justify-center text-navy-900 text-sm font-bold">
                  {getInitials(user.fullName)}
                </div>
                <div>
                  <p className="text-white text-sm font-medium">
                    {user.fullName}
                  </p>
                </div>
              </div>
              <Link
                href="/favorites"
                onClick={onClose}
                className="text-slate-400 hover:text-white text-sm transition-colors"
              >
                {'\u2764\uFE0F \u10E0\u10E9\u10D4\u10E3\u10DA\u10D4\u10D1\u10D8'}
              </Link>
              <Link
                href="/dashboard"
                onClick={onClose}
                className="text-slate-400 hover:text-white text-sm transition-colors"
              >
                {'\u10E9\u10D4\u10DB\u10D8 \u10DE\u10D0\u10DC\u10D4\u10DA\u10D8'}
              </Link>
              <Link
                href="/settings"
                onClick={onClose}
                className="text-slate-400 hover:text-white text-sm transition-colors"
              >
                {'\u10DE\u10D0\u10E0\u10D0\u10DB\u10D4\u10E2\u10E0\u10D4\u10D1\u10D8'}
              </Link>
              <button
                onClick={() => {
                  logout();
                  onClose();
                }}
                className="text-left text-slate-400 hover:text-white text-sm transition-colors"
              >
                {'\u10D2\u10D0\u10E1\u10D5\u10DA\u10D0'}
              </button>
            </div>
          ) : (
            <div className="flex flex-col gap-3">
              <Link
                href="/auth/login"
                onClick={onClose}
                className="text-slate-400 hover:text-white text-sm transition-colors"
              >
                შესვლა
              </Link>
              <Link
                href="/auth/register"
                onClick={onClose}
                className="inline-block text-center px-4 py-2 bg-amber-500 hover:bg-amber-400 text-navy-900 text-sm font-semibold rounded-lg transition-colors"
              >
                რეგისტრაცია
              </Link>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
