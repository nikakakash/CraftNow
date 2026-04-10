'use client';

import { useState, type FormEvent } from 'react';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';

const CONTACT_INFO = [
  { icon: '\u{1F4CD}', label: '\u10DB\u10D8\u10E1\u10D0\u10DB\u10D0\u10E0\u10D7\u10D8', value: '\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8, \u10E1\u10D0\u10E5\u10D0\u10E0\u10D7\u10D5\u10D4\u10DA\u10DD' },
  { icon: '\u{1F4E7}', label: '\u10D4\u10DA. \u10E4\u10DD\u10E1\u10E2\u10D0', value: 'info@craftnow.ge' },
  { icon: '\u{1F4F1}', label: '\u10E2\u10D4\u10DA\u10D4\u10E4\u10DD\u10DC\u10D8', value: '+995 XXX XXX XXX' },
  { icon: '\u{1F550}', label: '\u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD \u10E1\u10D0\u10D0\u10D7\u10D4\u10D1\u10D8', value: '\u10DD\u10E0\u10E8\u10D0\u10D1\u10D0\u10D7\u10D8-\u10DE\u10D0\u10E0\u10D0\u10E1\u10D9\u10D4\u10D5\u10D8, 09:00-18:00' },
];

export default function ContactPage() {
  const [sent, setSent] = useState(false);
  const [form, setForm] = useState({ name: '', email: '', message: '' });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setSent(true);
  };

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-5xl mx-auto">
        {/* Hero */}
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl font-extrabold gradient-text mb-4">
            {'\u10D9\u10DD\u10DC\u10E2\u10D0\u10E5\u10E2\u10D8'}
          </h1>
          <p className="text-slate-400 text-lg">
            {'\u10D3\u10D0\u10D2\u10D5\u10D8\u10D9\u10D0\u10D5\u10E8\u10D8\u10E0\u10D3\u10D8\u10D7 \u10D3\u10D0 \u10E1\u10D8\u10D0\u10DB\u10DD\u10D5\u10DC\u10D4\u10D1\u10D8\u10D7 \u10D2\u10D8\u10DE\u10D0\u10E1\u10E3\u10EE\u10DD\u10D7'}
          </p>
        </section>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
          {/* Contact Form */}
          <GlassCard className="p-8">
            <h2 className="text-xl font-bold text-white mb-6">
              {'\u10DB\u10DD\u10D2\u10D5\u10EC\u10D4\u10E0\u10D4\u10D7'}
            </h2>
            {sent ? (
              <div className="text-center py-8">
                <div className="text-4xl mb-4">{'\u2705'}</div>
                <p className="text-white font-medium mb-2">
                  {'\u10E8\u10D4\u10E2\u10E7\u10DD\u10D1\u10D8\u10DC\u10D4\u10D1\u10D0 \u10D2\u10D0\u10D2\u10D6\u10D0\u10D5\u10DC\u10D8\u10DA\u10D8\u10D0!'}
                </p>
                <p className="text-slate-400 text-sm">
                  {'\u10E9\u10D5\u10D4\u10DC \u10DB\u10D0\u10DA\u10D4 \u10D3\u10D0\u10D2\u10D8\u10D9\u10D0\u10D5\u10E8\u10D8\u10E0\u10D3\u10D4\u10D1\u10D8\u10D7.'}
                </p>
              </div>
            ) : (
              <form onSubmit={handleSubmit} className="space-y-4">
                <div>
                  <label className="block text-sm text-slate-300 mb-1">
                    {'\u10E1\u10D0\u10EE\u10D4\u10DA\u10D8'}
                  </label>
                  <input
                    type="text"
                    required
                    value={form.name}
                    onChange={(e) => setForm({ ...form, name: e.target.value })}
                    className="w-full px-4 py-2.5 bg-white/5 border border-white/10 rounded-xl text-white placeholder:text-slate-500 focus:outline-none focus:border-amber-500/50 transition-colors"
                    placeholder={'\u10D7\u10E5\u10D5\u10D4\u10DC\u10D8 \u10E1\u10D0\u10EE\u10D4\u10DA\u10D8'}
                  />
                </div>
                <div>
                  <label className="block text-sm text-slate-300 mb-1">
                    {'\u10D4\u10DA. \u10E4\u10DD\u10E1\u10E2\u10D0'}
                  </label>
                  <input
                    type="email"
                    required
                    value={form.email}
                    onChange={(e) => setForm({ ...form, email: e.target.value })}
                    className="w-full px-4 py-2.5 bg-white/5 border border-white/10 rounded-xl text-white placeholder:text-slate-500 focus:outline-none focus:border-amber-500/50 transition-colors"
                    placeholder="example@email.com"
                  />
                </div>
                <div>
                  <label className="block text-sm text-slate-300 mb-1">
                    {'\u10E8\u10D4\u10E2\u10E7\u10DD\u10D1\u10D8\u10DC\u10D4\u10D1\u10D0'}
                  </label>
                  <textarea
                    required
                    rows={5}
                    value={form.message}
                    onChange={(e) => setForm({ ...form, message: e.target.value })}
                    className="w-full px-4 py-2.5 bg-white/5 border border-white/10 rounded-xl text-white placeholder:text-slate-500 focus:outline-none focus:border-amber-500/50 transition-colors resize-none"
                    placeholder={'\u10D7\u10E5\u10D5\u10D4\u10DC\u10D8 \u10E8\u10D4\u10E2\u10E7\u10DD\u10D1\u10D8\u10DC\u10D4\u10D1\u10D0...'}
                  />
                </div>
                <Button type="submit" size="lg" className="w-full">
                  {'\u10D2\u10D0\u10D2\u10D6\u10D0\u10D5\u10DC\u10D0'}
                </Button>
              </form>
            )}
          </GlassCard>

          {/* Contact Info */}
          <GlassCard className="p-8">
            <h2 className="text-xl font-bold text-white mb-6">
              {'\u10E1\u10D0\u10D9\u10DD\u10DC\u10E2\u10D0\u10E5\u10E2\u10DD \u10D8\u10DC\u10E4\u10DD\u10E0\u10DB\u10D0\u10EA\u10D8\u10D0'}
            </h2>
            <div className="space-y-6">
              {CONTACT_INFO.map((info) => (
                <div key={info.label} className="flex items-start gap-4">
                  <span className="text-2xl">{info.icon}</span>
                  <div>
                    <p className="text-slate-400 text-sm">{info.label}</p>
                    <p className="text-white font-medium">{info.value}</p>
                  </div>
                </div>
              ))}
            </div>
          </GlassCard>
        </div>
      </div>
    </main>
  );
}
