'use client';

import { Suspense, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

function LoginForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { login } = useAuth();

  const [phoneOrEmail, setPhoneOrEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await login({ phoneOrEmail, password });
      const redirect = searchParams.get('redirect') || '/dashboard';
      router.push(redirect);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'შესვლა ვერ მოხერხდა');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center px-4 page-glow">
      <GlassCard className="max-w-md w-full p-8">
        <h1 className="text-3xl font-bold gradient-text mb-2">შესვლა</h1>
        <p className="text-slate-400 mb-6">თქვენს ანგარიშში შესვლა</p>

        {error && (
          <div className="mb-4 p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          <Input
            label="ტელეფონი ან ელ. ფოსტა"
            value={phoneOrEmail}
            onChange={(e) => setPhoneOrEmail(e.target.value)}
            placeholder="მაგ: 555123456 ან user@email.com"
            required
          />
          <Input
            label="პაროლი"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder="შეიყვანეთ პაროლი"
            required
          />
          <Button type="submit" variant="primary" className="w-full" disabled={loading}>
            {loading ? 'იტვირთება...' : 'შესვლა'}
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-slate-400">
          არ გაქვთ ანგარიში?{' '}
          <Link href="/auth/register" className="text-amber-400 hover:text-amber-300 transition-colors">
            რეგისტრაცია
          </Link>
        </p>
      </GlassCard>
    </div>
  );
}

export default function LoginPage() {
  return (
    <Suspense>
      <LoginForm />
    </Suspense>
  );
}
