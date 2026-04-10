'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { UserRole, TradeType } from '@/lib/types';

const TRADE_OPTIONS = [
  { value: TradeType.Plumber, label: 'სანტექნიკი', icon: '\uD83D\uDD27' },
  { value: TradeType.Electrician, label: 'ელექტრიკი', icon: '\u26A1' },
  { value: TradeType.Carpenter, label: 'ხის ოსტატი', icon: '\uD83E\uDE9A' },
];

export default function RegisterPage() {
  const router = useRouter();
  const { register } = useAuth();

  const [role, setRole] = useState<UserRole>(UserRole.Customer);
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [trades, setTrades] = useState<TradeType[]>([]);
  const [bio, setBio] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const toggleTrade = (trade: TradeType) => {
    setTrades((prev) =>
      prev.includes(trade) ? prev.filter((t) => t !== trade) : [...prev, trade]
    );
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await register({
        firstName,
        lastName,
        phoneNumber,
        email: email || undefined,
        password,
        role,
        trades: role === UserRole.Craftsman ? trades : undefined,
        bio: role === UserRole.Craftsman && bio ? bio : undefined,
      });
      router.push('/');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'რეგისტრაცია ვერ მოხერხდა');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center px-4 py-12 page-glow">
      <GlassCard className="max-w-lg w-full p-8">
        <h1 className="text-3xl font-bold gradient-text mb-6">რეგისტრაცია</h1>

        {/* Role selector */}
        <div className="grid grid-cols-2 gap-3 mb-6">
          <button
            type="button"
            onClick={() => setRole(UserRole.Customer)}
            className={`p-4 rounded-xl border text-center transition-all duration-300 ${
              role === UserRole.Customer
                ? 'border-amber-500/50 bg-amber-500/10 text-amber-400 shadow-[0_0_15px_rgba(245,158,11,0.1)]'
                : 'border-navy-700 bg-navy-800 text-slate-400 hover:border-amber-500/30'
            }`}
          >
            <span className="text-2xl block mb-1">{'\uD83C\uDFE0'}</span>
            <span className="text-sm font-medium">მომხმარებელი</span>
          </button>
          <button
            type="button"
            onClick={() => setRole(UserRole.Craftsman)}
            className={`p-4 rounded-xl border text-center transition-all duration-300 ${
              role === UserRole.Craftsman
                ? 'border-amber-500/50 bg-amber-500/10 text-amber-400 shadow-[0_0_15px_rgba(245,158,11,0.1)]'
                : 'border-navy-700 bg-navy-800 text-slate-400 hover:border-amber-500/30'
            }`}
          >
            <span className="text-2xl block mb-1">{'\uD83D\uDD27'}</span>
            <span className="text-sm font-medium">ხელოსანი</span>
          </button>
        </div>

        {error && (
          <div className="mb-4 p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          <Input
            label="სახელი"
            value={firstName}
            onChange={(e) => setFirstName(e.target.value)}
            placeholder="თქვენი სახელი"
            required
          />
          <Input
            label="გვარი"
            value={lastName}
            onChange={(e) => setLastName(e.target.value)}
            placeholder="თქვენი გვარი"
            required
          />
          <div>
            <label className="block text-sm font-medium text-slate-300 mb-1.5">
              ტელეფონი
            </label>
            <div className="flex">
              <span className="inline-flex items-center px-3 rounded-l-lg border border-r-0 border-white/10 bg-navy-800 text-slate-400 text-sm">
                +995
              </span>
              <input
                type="tel"
                value={phoneNumber}
                onChange={(e) => setPhoneNumber(e.target.value)}
                placeholder="5XX XXX XXX"
                required
                className="flex-1 px-4 py-2.5 bg-navy-800/50 border border-white/10 rounded-r-lg text-white placeholder-slate-500 text-sm focus:outline-none focus:border-amber-500/50 focus:ring-1 focus:ring-amber-500/20 transition-all"
              />
            </div>
          </div>
          <Input
            label="ელ. ფოსტა (არასავალდებულო)"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="user@email.com"
          />
          <Input
            label="პაროლი"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder="მინიმუმ 6 სიმბოლო"
            required
          />

          {/* Craftsman-specific fields */}
          <div
            className={`overflow-hidden transition-all duration-500 ${
              role === UserRole.Craftsman
                ? 'max-h-96 opacity-100'
                : 'max-h-0 opacity-0'
            }`}
          >
            <div className="flex flex-col gap-4 pt-2">
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">
                  სპეციალობა
                </label>
                <div className="flex gap-2 flex-wrap">
                  {TRADE_OPTIONS.map((trade) => {
                    const selected = trades.includes(trade.value);
                    return (
                      <button
                        key={trade.value}
                        type="button"
                        onClick={() => toggleTrade(trade.value)}
                        className={`px-4 py-2 rounded-xl border text-sm font-medium transition-all duration-300 ${
                          selected
                            ? 'border-amber-500/50 bg-amber-500/10 text-amber-400'
                            : 'border-navy-600 bg-navy-800 text-slate-400 hover:border-amber-500/30'
                        }`}
                      >
                        {trade.icon} {trade.label}
                      </button>
                    );
                  })}
                </div>
              </div>
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-1.5">
                  ბიო (არასავალდებულო)
                </label>
                <textarea
                  value={bio}
                  onChange={(e) => setBio(e.target.value)}
                  placeholder="მოკლედ თქვენი გამოცდილების შესახებ..."
                  rows={3}
                  className="w-full px-4 py-2.5 bg-navy-800/50 border border-white/10 rounded-lg text-white placeholder-slate-500 text-sm focus:outline-none focus:border-amber-500/50 focus:ring-1 focus:ring-amber-500/20 transition-all resize-none"
                />
              </div>
            </div>
          </div>

          <Button type="submit" variant="primary" className="w-full" disabled={loading}>
            {loading ? 'იტვირთება...' : 'რეგისტრაცია'}
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-slate-400">
          უკვე გაქვთ ანგარიში?{' '}
          <Link href="/auth/login" className="text-amber-400 hover:text-amber-300 transition-colors">
            შესვლა
          </Link>
        </p>
      </GlassCard>
    </div>
  );
}
