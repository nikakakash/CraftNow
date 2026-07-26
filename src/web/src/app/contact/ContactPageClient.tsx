'use client';

import { useState, type FormEvent } from 'react';
import { useLanguage } from '@/lib/i18n';
import { useErrorMessage } from '@/lib/i18n';
import { Button } from '@/components/ui/Button';
import { api } from '@/lib/api';
import { COMPANY } from '@/lib/company';
import { MapPin, Mail, Phone, Clock } from 'lucide-react';

export default function ContactPageClient() {
  const [sent, setSent] = useState(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState('');
  const [form, setForm] = useState({ name: '', email: '', message: '' });
  const { t, locale } = useLanguage();
  const errMsg = useErrorMessage();

  const legalName = locale === 'ka' ? COMPANY.legalNameKa : COMPANY.legalNameEn;

  const CONTACT_INFO = [
    { icon: MapPin, label: t('contact.addressLabel'), value: t('contact.addressValue'), href: undefined as string | undefined },
    { icon: Mail, label: t('contact.emailLabel'), value: COMPANY.email, href: `mailto:${COMPANY.email}` },
    { icon: Phone, label: t('contact.phoneLabel'), value: COMPANY.phone, href: `tel:${COMPANY.phoneHref}` },
    { icon: Clock, label: t('contact.hoursLabel'), value: t('contact.hoursValue'), href: undefined as string | undefined },
  ];

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setSending(true);
    try {
      await api.contact.submit(form);
      setSent(true);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setSending(false);
    }
  };

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-5xl mx-auto">
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl text-stone-900 dark:text-stone-100 font-extrabold mb-4">
            {t('contact.title')}
          </h1>
          <p className="text-stone-500 dark:text-stone-400 text-lg">
            {t('contact.subtitle')}
          </p>
        </section>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-8">
            <h2 className="text-xl font-bold text-stone-900 dark:text-stone-100 mb-6">
              {t('contact.writeUs')}
            </h2>
            {sent ? (
              <div className="text-center py-8">
                <div className="text-4xl mb-4">{'\u2705'}</div>
                <p className="text-stone-900 dark:text-stone-100 font-medium mb-2">
                  {t('contact.sent')}
                </p>
                <p className="text-stone-500 dark:text-stone-400 text-sm">
                  {t('contact.sentSubtext')}
                </p>
              </div>
            ) : (
              <form onSubmit={handleSubmit} className="space-y-4">
                <div>
                  <label className="block text-sm text-stone-700 dark:text-stone-300 mb-1">
                    {t('contact.name')}
                  </label>
                  <input
                    type="text"
                    required
                    value={form.name}
                    onChange={(e) => setForm({ ...form, name: e.target.value })}
                    className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500/50 transition-colors"
                    placeholder={t('contact.namePlaceholder')}
                  />
                </div>
                <div>
                  <label className="block text-sm text-stone-700 dark:text-stone-300 mb-1">
                    {t('contact.email')}
                  </label>
                  <input
                    type="email"
                    required
                    value={form.email}
                    onChange={(e) => setForm({ ...form, email: e.target.value })}
                    className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500/50 transition-colors"
                    placeholder="example@email.com"
                  />
                </div>
                <div>
                  <label className="block text-sm text-stone-700 dark:text-stone-300 mb-1">
                    {t('contact.message')}
                  </label>
                  <textarea
                    required
                    rows={5}
                    value={form.message}
                    onChange={(e) => setForm({ ...form, message: e.target.value })}
                    className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:border-amber-500/50 transition-colors resize-none"
                    placeholder={t('contact.messagePlaceholder')}
                  />
                </div>
                {error && (
                  <p role="alert" className="text-sm text-red-600 dark:text-red-400">{error}</p>
                )}
                <Button type="submit" size="lg" className="w-full" disabled={sending}>
                  {sending ? t('common.sending') || 'Sending...' : t('contact.send')}
                </Button>
              </form>
            )}
          </div>

          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-8">
            <h2 className="text-xl font-bold text-stone-900 dark:text-stone-100 mb-6">
              {t('contact.contactInfo')}
            </h2>
            <div className="space-y-6">
              {CONTACT_INFO.map((info) => (
                <div key={info.label} className="flex items-start gap-4">
                  <info.icon className="w-5 h-5 mt-0.5" style={{ color: 'var(--accent)' }} />
                  <div>
                    <p className="text-stone-500 dark:text-stone-400 text-sm">{info.label}</p>
                    {info.href ? (
                      <a
                        href={info.href}
                        className="text-stone-900 dark:text-stone-100 font-medium hover:text-amber-600 dark:hover:text-amber-400 transition-colors"
                      >
                        {info.value}
                      </a>
                    ) : (
                      <p className="text-stone-900 dark:text-stone-100 font-medium">{info.value}</p>
                    )}
                  </div>
                </div>
              ))}
            </div>

            {/* Legal identity (merchant details) */}
            <div className="mt-6 pt-6 border-t border-[#e8e2d6] dark:border-stone-800">
              <p className="text-stone-500 dark:text-stone-400 text-sm mb-1">{t('terms.merchantTitle')}</p>
              <p className="text-stone-900 dark:text-stone-100 font-medium">{legalName}</p>
              <p className="text-stone-500 dark:text-stone-400 text-sm mt-0.5">
                {t('terms.idCodeLabel')}: {COMPANY.idCode}
              </p>
            </div>
          </div>
        </div>
      </div>
    </main>
  );
}
