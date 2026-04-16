'use client';

import { useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

interface BidFormProps {
  jobId: string;
  onSuccess: () => void;
}

export function BidForm({ jobId, onSuccess }: BidFormProps) {
  const [price, setPrice] = useState('');
  const [message, setMessage] = useState('');
  const [proposedDate, setProposedDate] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const { t } = useLanguage();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await api.jobs.bid(jobId, {
        price: Number(price),
        message,
        proposedDate: proposedDate || undefined,
      });
      setPrice('');
      setMessage('');
      onSuccess();
    } catch (err) {
      setError(err instanceof Error ? err.message : t('bids.sendFailed'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/50 rounded-[12px] p-5">
      <h3 className="text-stone-900 dark:text-stone-100 font-semibold text-sm mb-4">
        {t('bids.sendBid')}
      </h3>

      {error && (
        <div className="mb-3 p-3 rounded-lg bg-red-50 border border-red-200 text-red-600 text-sm">
          {error}
        </div>
      )}

      <form onSubmit={handleSubmit} className="flex flex-col gap-3">
        <Input
          label={t('bids.price')}
          type="number"
          value={price}
          onChange={(e) => setPrice(e.target.value)}
          placeholder="0.00"
          min="0"
          step="0.01"
          required
        />
        <div>
          <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
            {t('bids.message')}
          </label>
          <textarea
            value={message}
            onChange={(e) => setMessage(e.target.value)}
            placeholder={t('bids.messagePlaceholder')}
            rows={3}
            required
            className="w-full px-4 py-2.5 bg-white border-[1.5px] border-stone-300 rounded-[10px] text-stone-900 placeholder-stone-400 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all resize-none"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
            {t('bids.proposedDate')}
          </label>
          <div className="grid grid-cols-2 gap-3">
            <input
              type="date"
              value={proposedDate.split('T')[0] || ''}
              onChange={(e) => {
                const time = proposedDate.split('T')[1] || '10:00';
                setProposedDate(e.target.value ? `${e.target.value}T${time}` : '');
              }}
              min={new Date().toISOString().split('T')[0]}
              className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] text-stone-900 dark:text-stone-100 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all"
            />
            <input
              type="time"
              value={proposedDate.split('T')[1] || ''}
              onChange={(e) => {
                const date = proposedDate.split('T')[0] || new Date().toISOString().split('T')[0];
                setProposedDate(e.target.value ? `${date}T${e.target.value}` : proposedDate);
              }}
              className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] text-stone-900 dark:text-stone-100 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all"
            />
          </div>
        </div>
        <Button type="submit" variant="primary" className="w-full" disabled={loading}>
          {loading ? t('common.loading') : t('bids.submit')}
        </Button>
      </form>
    </div>
  );
}
