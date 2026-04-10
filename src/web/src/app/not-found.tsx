import Link from 'next/link';

export default function NotFound() {
  return (
    <div className="min-h-screen page-glow flex items-center justify-center px-4">
      <div className="glass p-12 rounded-2xl text-center max-w-md w-full">
        <h1 className="text-8xl font-extrabold gradient-text mb-4">404</h1>
        <p className="text-xl text-slate-400 mb-8">
          {'\u10D2\u10D5\u10D4\u10E0\u10D3\u10D8 \u10D5\u10D4\u10E0 \u10DB\u10DD\u10D8\u10EB\u10D4\u10D1\u10DC\u10D0'}
        </p>
        <Link
          href="/"
          className="inline-flex items-center justify-center gap-2 px-7 py-3.5 text-base font-bold rounded-xl bg-gradient-to-r from-amber-500 to-amber-600 text-navy-900 hover:shadow-lg hover:shadow-amber-500/25 hover:scale-[1.02] transition-all duration-300"
        >
          {'\u10DB\u10D7\u10D0\u10D5\u10D0\u10E0 \u10D2\u10D5\u10D4\u10E0\u10D3\u10D6\u10D4 \u10D3\u10D0\u10D1\u10E0\u10E3\u10DC\u10D4\u10D1\u10D0'}
        </Link>
      </div>
    </div>
  );
}
