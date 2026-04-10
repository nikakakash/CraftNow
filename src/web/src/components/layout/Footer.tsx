import Link from 'next/link';

const NAV_LINKS = [
  { href: '/', label: '\u10DB\u10D7\u10D0\u10D5\u10D0\u10E0\u10D8' },
  { href: '/craftsmen', label: '\u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D4\u10D1\u10D8' },
  { href: '/jobs', label: '\u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8' },
  { href: '/favorites', label: '\u10E0\u10E9\u10D4\u10E3\u10DA\u10D4\u10D1\u10D8' },
  { href: '/settings', label: '\u10DE\u10D0\u10E0\u10D0\u10DB\u10D4\u10E2\u10E0\u10D4\u10D1\u10D8' },
];

const INFO_LINKS = [
  { href: '/about', label: '\u10E9\u10D5\u10D4\u10DC\u10E1 \u10E8\u10D4\u10E1\u10D0\u10EE\u10D4\u10D1' },
  { href: '/faq', label: 'FAQ' },
  { href: '/contact', label: '\u10D9\u10DD\u10DC\u10E2\u10D0\u10E5\u10E2\u10D8' },
];

export function Footer() {
  return (
    <footer className="bg-navy-950 border-t border-white/5 py-12 mt-auto">
      <div className="max-w-6xl mx-auto px-4 md:px-8">
        <div className="grid grid-cols-1 md:grid-cols-4 gap-8">
          {/* Col 1: Brand */}
          <div>
            <span className="gradient-text font-extrabold text-xl">
              CraftNow
            </span>
            <p className="mt-2 text-slate-500 text-sm">
              {'\u10E1\u10D0\u10E3\u10D9\u10D4\u10D7\u10D4\u10E1\u10DD \u10EE\u10D4\u10DA\u10DD\u10E1\u10DC\u10D4\u10D1\u10D8 \u10D4\u10E0\u10D7 \u10D0\u10D3\u10D2\u10D8\u10DA\u10D0\u10E1'}
            </p>
          </div>

          {/* Col 2: Navigation */}
          <div>
            <h3 className="text-slate-400 font-semibold text-sm mb-3">
              {'\u10DC\u10D0\u10D5\u10D8\u10D2\u10D0\u10EA\u10D8\u10D0'}
            </h3>
            <ul className="space-y-2">
              {NAV_LINKS.map((link) => (
                <li key={link.href}>
                  <Link
                    href={link.href}
                    className="text-slate-500 hover:text-slate-300 text-sm transition-colors"
                  >
                    {link.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          {/* Col 3: Information */}
          <div>
            <h3 className="text-slate-400 font-semibold text-sm mb-3">
              {'\u10D8\u10DC\u10E4\u10DD\u10E0\u10DB\u10D0\u10EA\u10D8\u10D0'}
            </h3>
            <ul className="space-y-2">
              {INFO_LINKS.map((link) => (
                <li key={link.href}>
                  <Link
                    href={link.href}
                    className="text-slate-500 hover:text-slate-300 text-sm transition-colors"
                  >
                    {link.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          {/* Col 4: Contact */}
          <div>
            <h3 className="text-slate-400 font-semibold text-sm mb-3">
              {'\u10D9\u10DD\u10DC\u10E2\u10D0\u10E5\u10E2\u10D8'}
            </h3>
            <p className="text-slate-500 text-sm">{'\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8, \u10E1\u10D0\u10E5\u10D0\u10E0\u10D7\u10D5\u10D4\u10DA\u10DD'}</p>
            <p className="text-slate-500 text-sm mt-1">+995 XXX XXX XXX</p>
          </div>
        </div>

        <div className="mt-10 pt-6 border-t border-white/5 flex flex-col sm:flex-row items-center justify-between gap-3">
          <p className="text-slate-500 text-xs">
            &copy; 2024 CraftNow. {'\u10E7\u10D5\u10D4\u10DA\u10D0 \u10E3\u10E4\u10DA\u10D4\u10D1\u10D0 \u10D3\u10D0\u10EA\u10E3\u10DA\u10D8\u10D0.'}
          </p>
          <div className="flex items-center gap-2 text-slate-500 text-xs">
            <Link href="/terms" className="hover:text-slate-300 transition-colors">
              {'\u10DB\u10DD\u10DB\u10E1\u10D0\u10EE\u10E3\u10E0\u10D4\u10D1\u10D8\u10E1 \u10DE\u10D8\u10E0\u10DD\u10D1\u10D4\u10D1\u10D8'}
            </Link>
            <span>|</span>
            <Link href="/privacy" className="hover:text-slate-300 transition-colors">
              {'\u10D9\u10DD\u10DC\u10E4\u10D8\u10D3\u10D4\u10DC\u10EA\u10D8\u10D0\u10DA\u10E3\u10E0\u10DD\u10D1\u10D0'}
            </Link>
          </div>
        </div>
      </div>
    </footer>
  );
}
