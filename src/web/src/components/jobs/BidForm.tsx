'use client';

import { useState } from 'react';
import { api } from '@/lib/api';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

interface BidFormProps {
  jobId: string;
  onSuccess: () => void;
}

export function BidForm({ jobId, onSuccess }: BidFormProps) {
  const [price, setPrice] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await api.jobs.bid(jobId, {
        price: Number(price),
        message,
      });
      setPrice('');
      setMessage('');
      onSuccess();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'შეთავაზება ვერ გაიგზავნა');
    } finally {
      setLoading(false);
    }
  };

  return (
    <GlassCard className="p-5">
      <h3 className="text-white font-semibold text-sm mb-4">
        შეთავაზების გაგზავნა
      </h3>

      {error && (
        <div className="mb-3 p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
          {error}
        </div>
      )}

      <form onSubmit={handleSubmit} className="flex flex-col gap-3">
        <Input
          label="ფასი (\u20BE)"
          type="number"
          value={price}
          onChange={(e) => setPrice(e.target.value)}
          placeholder="0.00"
          min="0"
          step="0.01"
          required
        />
        <div>
          <label className="block text-sm font-medium text-slate-300 mb-1.5">
            შეტყობინება
          </label>
          <textarea
            value={message}
            onChange={(e) => setMessage(e.target.value)}
            placeholder="აღწერეთ თქვენი შეთავაზება..."
            rows={3}
            required
            className="w-full px-4 py-2.5 bg-navy-800/50 border border-white/10 rounded-lg text-white placeholder-slate-500 text-sm focus:outline-none focus:border-amber-500/50 focus:ring-1 focus:ring-amber-500/20 transition-all resize-none"
          />
        </div>
        <Button type="submit" variant="primary" className="w-full" disabled={loading}>
          {loading ? 'იტვირთება...' : 'შეთავაზების გაგზავნა'}
        </Button>
      </form>
    </GlassCard>
  );
}
