'use client';

import { Suspense, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { useToast } from '@/components/ui/Toast';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { UserRole, TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { api } from '@/lib/api';
import { safeRedirect } from '@/lib/utils';
import { Upload, X } from 'lucide-react';

function RegisterContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { register } = useAuth();
  const { t } = useLanguage();
  const { showToast } = useToast();

  const TRADE_OPTIONS = ALL_TRADES.map(trade => ({
    value: trade,
    label: t(`trades.${TRADE_KEYS[trade]}`),
    icon: TRADE_ICONS[trade],
  }));

  const preselect = searchParams.get('role');
  const [role, setRole] = useState<UserRole>(
    preselect === 'craftsman' ? UserRole.Craftsman : UserRole.Customer,
  );
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [trades, setTrades] = useState<TradeType[]>([]);
  const [bio, setBio] = useState('');
  const [portfolioFiles, setPortfolioFiles] = useState<File[]>([]);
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

    // M16: client-side validation before the API roundtrip. The backend
    // still enforces the same contracts, but surfacing field-level errors
    // here means a laggy network doesn't leave users wondering if they hit
    // submit twice. Bounds mirror RegisterRequest DataAnnotations exactly.
    const emailOk = /^\S+@\S+\.\S+$/.test(email.trim());
    // Georgian mobile: exactly 9 digits (input already strips non-digits and
    // caps at 9). The +995 prefix is prepended at submit time.
    const phoneOk = phoneNumber.length === 9;
    // Mirror the server policy (AddCraftNowAuth.cs): length 8–100, at least one
    // letter and one digit. Checking here means the user gets the clear localized
    // message instead of a raw Identity error string from the API.
    const passwordOk =
      password.length >= 8 &&
      password.length <= 100 &&
      /[A-Za-z]/.test(password) &&
      /\d/.test(password);
    const bioOk = !bio || bio.length <= 1000;

    if (!firstName.trim() || !lastName.trim()) {
      setError(t('register.registerFailed') || 'Please fill in your name.');
      return;
    }
    if (!emailOk) {
      setError(t('register.invalidEmail') || 'Please enter a valid email address.');
      return;
    }
    if (!phoneOk) {
      setError(t('register.invalidPhone') || 'Please enter a valid phone number.');
      return;
    }
    if (!passwordOk) {
      setError(t('register.invalidPassword') || 'Password must be at least 8 characters.');
      return;
    }
    if (!bioOk) {
      setError(t('register.invalidBio') || 'Bio cannot exceed 1000 characters.');
      return;
    }

    setLoading(true);
    try {
      await register({
        firstName,
        lastName,
        phoneNumber: `+995${phoneNumber}`,
        email,
        password,
        role,
        trades: role === UserRole.Craftsman ? trades : undefined,
        bio: role === UserRole.Craftsman && bio ? bio : undefined,
      });

      // New craftsmen land as VerificationStatus.Pending (see AuthService).
      // Surface that immediately — mobile has no visible bell at signup, so a
      // toast tells them the account is under review and persists onto the
      // landing page (ToastProvider lives in the root layout).
      if (role === UserRole.Craftsman) {
        showToast({
          title: t('register.pendingTitle'),
          body: t('register.pendingBody'),
          variant: 'success',
          duration: 9000,
        });
      }

      // Upload portfolio photos AFTER registration (now authenticated).
      // Best-effort: a failed upload shouldn't block the registration.
      if (role === UserRole.Craftsman && portfolioFiles.length > 0) {
        try {
          const urls = await Promise.all(
            portfolioFiles.map(f => api.files.upload(f, 'portfolio')),
          );
          if (urls.length > 0) {
            await api.auth.updateProfile({ portfolioUrls: urls });
          }
        } catch {
          // Swallow — craftsman can re-upload from settings later.
        }
      }

      // Return the new user to where they came from (e.g. /jobs), else home.
      router.push(safeRedirect(searchParams.get('redirect'), '/'));
    } catch (err) {
      setError(err instanceof Error ? err.message : t('register.registerFailed'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center px-4 py-12">
      <GlassCard className="max-w-lg w-full p-8">
        <h1 className="text-3xl font-extrabold text-stone-900 dark:text-stone-100 mb-6">{t('register.title')}</h1>

        {/* Role selector */}
        <div className="grid grid-cols-2 gap-3 mb-6">
          <button
            type="button"
            onClick={() => setRole(UserRole.Customer)}
            className={`p-4 rounded-xl border text-center transition-all duration-300 ${
              role === UserRole.Customer
                ? 'border-amber-500/50 bg-amber-500/10 text-amber-600 dark:text-amber-400 shadow-[0_0_15px_rgba(245,158,11,0.1)]'
                : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 hover:border-amber-500/30'
            }`}
          >
            <span className="text-2xl block mb-1">{'\uD83C\uDFE0'}</span>
            <span className="text-sm font-medium">{t('register.customer')}</span>
          </button>
          <button
            type="button"
            onClick={() => setRole(UserRole.Craftsman)}
            className={`p-4 rounded-xl border text-center transition-all duration-300 ${
              role === UserRole.Craftsman
                ? 'border-amber-500/50 bg-amber-500/10 text-amber-600 dark:text-amber-400 shadow-[0_0_15px_rgba(245,158,11,0.1)]'
                : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 hover:border-amber-500/30'
            }`}
          >
            <span className="text-2xl block mb-1">{'\uD83D\uDD27'}</span>
            <span className="text-sm font-medium">{t('register.craftsman')}</span>
          </button>
        </div>

        {error && (
          <div role="alert" className="mb-4 p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          <Input
            label={t('register.firstName')}
            value={firstName}
            onChange={(e) => setFirstName(e.target.value)}
            placeholder={t('register.firstNamePlaceholder')}
            required
          />
          <Input
            label={t('register.lastName')}
            value={lastName}
            onChange={(e) => setLastName(e.target.value)}
            placeholder={t('register.lastNamePlaceholder')}
            required
          />
          <div>
            <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
              {t('register.phone')}
            </label>
            <div className="flex">
              <span className="inline-flex items-center px-3 rounded-l-lg border border-r-0 border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 text-sm">
                +995
              </span>
              <input
                type="tel"
                value={phoneNumber}
                inputMode="numeric"
                onChange={(e) => setPhoneNumber(e.target.value.replace(/\D/g, '').slice(0, 9))}
                placeholder="5XX XXX XXX"
                required
                className="flex-1 px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-r-lg text-stone-900 dark:text-stone-100 placeholder-stone-400 dark:placeholder:text-stone-500 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all"
              />
            </div>
          </div>
          <Input
            label={t('register.email')}
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="user@email.com"
            required
          />
          <Input
            label={t('register.password')}
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder={t('register.passwordPlaceholder')}
            required
          />

          {/* Craftsman-specific fields */}
          <div
            className={`overflow-hidden transition-all duration-500 ${
              role === UserRole.Craftsman
                ? 'max-h-[800px] opacity-100'
                : 'max-h-0 opacity-0'
            }`}
          >
            <div className="flex flex-col gap-4 pt-2">
              <div>
                <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-2">
                  {t('register.specialty')}
                </label>
                <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-2">
                  {TRADE_OPTIONS.map((trade) => {
                    const selected = trades.includes(trade.value);
                    return (
                      <button
                        key={trade.value}
                        type="button"
                        onClick={() => toggleTrade(trade.value)}
                        className={`px-4 py-2 rounded-xl border text-sm font-medium transition-all duration-300 ${
                          selected
                            ? 'border-amber-500/50 bg-amber-500/10 text-amber-600 dark:text-amber-400'
                            : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 hover:border-amber-500/30'
                        }`}
                      >
                        {trade.icon} {trade.label}
                      </button>
                    );
                  })}
                </div>
              </div>
              <div>
                <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
                  {t('register.bioOptional')}
                </label>
                <textarea
                  value={bio}
                  onChange={(e) => setBio(e.target.value)}
                  placeholder={t('register.bioPlaceholder')}
                  rows={3}
                  className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-lg text-stone-900 dark:text-stone-100 placeholder-stone-400 dark:placeholder:text-stone-500 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all resize-none"
                />
              </div>
              {/* Past work photos — files collected locally, uploaded after registration */}
              <div>
                <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1">
                  {t('register.pastWork')}
                </label>
                <p className="text-xs text-stone-400 dark:text-stone-500 mb-2">
                  {t('register.pastWorkDesc')}
                </p>
                {portfolioFiles.length > 0 && (
                  <div className="grid grid-cols-3 gap-2 mb-2">
                    {portfolioFiles.map((file, i) => (
                      <div key={`${file.name}-${i}`} className="relative group aspect-square rounded-lg overflow-hidden border border-stone-200 dark:border-stone-700">
                        <img
                          src={URL.createObjectURL(file)}
                          alt={`${t('register.pastWork')} ${i + 1}`}
                          className="w-full h-full object-cover"
                          onLoad={(e) => URL.revokeObjectURL((e.target as HTMLImageElement).src)}
                        />
                        <button
                          type="button"
                          onClick={() => setPortfolioFiles(prev => prev.filter((_, idx) => idx !== i))}
                          className="absolute top-1 right-1 bg-black/60 text-white rounded-full p-0.5 opacity-0 group-hover:opacity-100 transition-opacity"
                        >
                          <X size={14} />
                        </button>
                      </div>
                    ))}
                  </div>
                )}
                {portfolioFiles.length < 5 && (
                  <label
                    className="flex items-center justify-center gap-2 px-4 py-3 border-[1.5px] border-dashed border-stone-300 dark:border-stone-700 rounded-lg cursor-pointer text-sm text-stone-500 dark:text-stone-400 hover:border-amber-500/50 hover:text-amber-600 dark:hover:text-amber-400 transition-colors"
                  >
                    <Upload size={16} />
                    {t('register.pastWork')}
                    <input
                      type="file"
                      accept="image/*"
                      multiple
                      className="hidden"
                      onChange={(e) => {
                        const files = Array.from(e.target.files ?? []).filter(f => f.type.startsWith('image/'));
                        setPortfolioFiles(prev => [...prev, ...files].slice(0, 5));
                        e.target.value = '';
                      }}
                    />
                  </label>
                )}
              </div>
            </div>
          </div>

          <Button type="submit" variant="primary" className="w-full" disabled={loading}>
            {loading ? t('common.loading') : t('register.submit')}
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-stone-500 dark:text-stone-400">
          {t('register.hasAccount')}{' '}
          <Link href="/auth/login" className="text-amber-600 dark:text-amber-400 hover:text-amber-500 transition-colors">
            {t('nav.login')}
          </Link>
        </p>
      </GlassCard>
    </div>
  );
}

export default function RegisterPage() {
  return (
    <Suspense fallback={<div className="min-h-screen" />}>
      <RegisterContent />
    </Suspense>
  );
}
