'use client';

import { useState, useRef, useEffect } from 'react';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { api } from '@/lib/api';
import { dateToIso } from '@/lib/utils';
import { TRADE_KEYS } from '@/lib/constants';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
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
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const timerRef = useRef<ReturnType<typeof setTimeout>>(undefined);

  useEffect(() => () => { if (timerRef.current) clearTimeout(timerRef.current); }, []);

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
        // M13: backend now requires an ISO-8601 timestamp with offset; the
        // `<input type="date">` gives us "YYYY-MM-DD", so anchor to midnight UTC.
        preferredDate: dateToIso(preferredDate) ?? preferredDate,
        address: address || undefined,
        contactPhone: contactPhone ? `+995${contactPhone}` : undefined,
        imageUrls: imageUrls.length > 0 ? imageUrls : undefined,
      });
      setSuccess(true);
      timerRef.current = setTimeout(() => {
        onClose();
        setSuccess(false);
        setDescription('');
        setPreferredDate('');
        setAddress('');
        setContactPhone('');
        setImageUrls([]);
      }, 2000);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title={`${craftsman.fullName} \u2014 ${t('booking.modalTitle')}`}>
      {success ? (
        <div className="p-4 rounded-lg bg-green-50 border border-green-200 text-green-600 text-sm text-center">
          {t('booking.success')}
        </div>
      ) : (
        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          {error && (
            <div role="alert" className="p-3 rounded-lg bg-red-50 border border-red-200 text-red-600 text-sm">
              {error}
            </div>
          )}

          <div>
            <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
              {t('booking.specialty')}
            </label>
            <select
              value={tradeType}
              onChange={(e) => setTradeType(Number(e.target.value) as TradeType)}
              className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] text-stone-900 dark:text-stone-100 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all"
            >
              {craftsman.trades.map((trade) => (
                <option key={trade} value={trade}>
                  {t(`trades.${TRADE_KEYS[trade]}`)}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
              {t('booking.description')}
            </label>
            <textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder={t('booking.descriptionPlaceholder')}
              rows={3}
              required
              className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] text-stone-900 dark:text-stone-100 placeholder-stone-400 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all resize-none"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
              {t('booking.photos')}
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
                      className="w-16 h-16 object-cover rounded-lg border border-[#e8e2d6]"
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
            label={t('booking.address')}
            type="text"
            value={address}
            onChange={(e) => setAddress(e.target.value)}
            placeholder={t('booking.addressPlaceholder')}
          />

          <div>
            <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
              {t('booking.contactPhone')}
            </label>
            <div className="flex items-center gap-2">
              <span className="text-stone-500 text-sm shrink-0">+995</span>
              <input
                type="tel"
                value={contactPhone}
                onChange={(e) => setContactPhone(e.target.value.replace(/\D/g, '').slice(0, 9))}
                placeholder="5XX XXX XXX"
                className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] text-stone-900 dark:text-stone-100 placeholder-stone-400 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all"
              />
            </div>
          </div>

          <Input
            label={t('booking.preferredDate')}
            type="date"
            value={preferredDate}
            onChange={(e) => setPreferredDate(e.target.value)}
            min={today}
            required
          />

          <Button type="submit" variant="primary" className="w-full" disabled={loading}>
            {loading ? t('common.loading') : t('booking.submit')}
          </Button>
        </form>
      )}
    </Modal>
  );
}
