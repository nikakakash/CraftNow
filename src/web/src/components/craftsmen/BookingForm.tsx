'use client';

import { useState } from 'react';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { TRADE_LABELS } from '@/lib/constants';
import { api } from '@/lib/api';
import { Modal } from '@/components/ui/Modal';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { ImageUpload } from '@/components/ui/ImageUpload';

interface BookingFormProps {
  craftsman: CraftsmanProfile;
  isOpen: boolean;
  onClose: () => void;
}

export function BookingForm({ craftsman, isOpen, onClose }: BookingFormProps) {
  const [tradeType, setTradeType] = useState<TradeType>(
    craftsman.trades[0] ?? TradeType.Plumber
  );
  const [description, setDescription] = useState('');
  const [preferredDate, setPreferredDate] = useState('');
  const [address, setAddress] = useState('');
  const [contactPhone, setContactPhone] = useState('');
  const [imageUrls, setImageUrls] = useState<string[]>([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);
  const [loading, setLoading] = useState(false);

  const today = new Date().toISOString().split('T')[0];

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await api.bookings.create({
        craftsmanId: craftsman.id,
        tradeType,
        description,
        preferredDate,
        address: address || undefined,
        contactPhone: contactPhone ? `+995${contactPhone}` : undefined,
        imageUrls: imageUrls.length > 0 ? imageUrls : undefined,
      });
      setSuccess(true);
      setTimeout(() => {
        onClose();
        setSuccess(false);
        setDescription('');
        setPreferredDate('');
        setAddress('');
        setContactPhone('');
        setImageUrls([]);
      }, 2000);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'ჯავშანი ვერ შეიქმნა');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title={`${craftsman.fullName} \u2014 დაჯავშნე`}>
      {success ? (
        <div className="p-4 rounded-lg bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-sm text-center">
          ჯავშანი წარმატებით შეიქმნა!
        </div>
      ) : (
        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          {error && (
            <div className="p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
              {error}
            </div>
          )}

          <div>
            <label className="block text-sm font-medium text-slate-300 mb-1.5">
              სპეციალობა
            </label>
            <select
              value={tradeType}
              onChange={(e) => setTradeType(Number(e.target.value) as TradeType)}
              className="w-full px-4 py-2.5 bg-navy-800/50 border border-white/10 rounded-lg text-white text-sm focus:outline-none focus:border-amber-500/50 focus:ring-1 focus:ring-amber-500/20 transition-all"
            >
              {craftsman.trades.map((trade) => (
                <option key={trade} value={trade}>
                  {TRADE_LABELS[trade]}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-300 mb-1.5">
              აღწერა
            </label>
            <textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="აღწერეთ რა სამუშაოს საჭიროებთ..."
              rows={3}
              required
              className="w-full px-4 py-2.5 bg-navy-800/50 border border-white/10 rounded-lg text-white placeholder-slate-500 text-sm focus:outline-none focus:border-amber-500/50 focus:ring-1 focus:ring-amber-500/20 transition-all resize-none"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-300 mb-1.5">
              ფოტოები
            </label>
            <ImageUpload
              multiple
              type="jobs"
              maxFiles={5}
              onUpload={(url) => setImageUrls((prev) => [...prev, url])}
              onMultiUpload={(urls) => setImageUrls((prev) => [...prev, ...urls])}
            />
            {imageUrls.length > 0 && (
              <div className="flex flex-wrap gap-2 mt-2">
                {imageUrls.map((url, i) => (
                  <div key={i} className="relative group">
                    <img
                      src={url}
                      alt={`upload-${i}`}
                      className="w-16 h-16 object-cover rounded-lg border border-white/10"
                    />
                    <button
                      type="button"
                      onClick={() => setImageUrls((prev) => prev.filter((_, idx) => idx !== i))}
                      className="absolute -top-1.5 -right-1.5 w-5 h-5 bg-red-500 rounded-full text-white text-xs flex items-center justify-center opacity-0 group-hover:opacity-100 transition-opacity"
                    >
                      x
                    </button>
                  </div>
                ))}
              </div>
            )}
          </div>

          <Input
            label="მისამართი"
            type="text"
            value={address}
            onChange={(e) => setAddress(e.target.value)}
            placeholder="მაგ: ვაკე, ჭავჭავაძის 12"
          />

          <div>
            <label className="block text-sm font-medium text-slate-300 mb-1.5">
              საკონტაქტო ტელეფონი
            </label>
            <div className="flex items-center gap-2">
              <span className="text-slate-400 text-sm shrink-0">+995</span>
              <input
                type="tel"
                value={contactPhone}
                onChange={(e) => setContactPhone(e.target.value.replace(/\D/g, '').slice(0, 9))}
                placeholder="5XX XXX XXX"
                className="w-full px-4 py-2.5 bg-navy-800/50 border border-white/10 rounded-lg text-white placeholder-slate-500 text-sm focus:outline-none focus:border-amber-500/50 focus:ring-1 focus:ring-amber-500/20 transition-all"
              />
            </div>
          </div>

          <Input
            label="სასურველი თარიღი"
            type="date"
            value={preferredDate}
            onChange={(e) => setPreferredDate(e.target.value)}
            min={today}
            required
          />

          <Button type="submit" variant="primary" className="w-full" disabled={loading}>
            {loading ? 'იტვირთება...' : 'დაჯავშნე'}
          </Button>
        </form>
      )}
    </Modal>
  );
}
