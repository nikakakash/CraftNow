'use client';

import { useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';
import { ImageUpload } from '@/components/ui/ImageUpload';

interface VerificationSectionProps {
  status: 'None' | 'Pending' | 'Approved' | 'Denied' | string;
  deniedReason?: string;
  onStatusChange: (next: 'Pending') => void;
}

export function VerificationSection({
  status, deniedReason, onStatusChange,
}: VerificationSectionProps) {
  const { t } = useLanguage();
  const [documentUrl, setDocumentUrl] = useState('');
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState('');

  const canUpload = status === 'None' || status === 'Denied';

  const handleSubmit = async () => {
    if (!documentUrl) return;
    setLoading(true);
    try {
      await api.auth.updateProfile({ verificationDocumentUrl: documentUrl });
      onStatusChange('Pending');
      setSuccess(t('settings.verificationPending'));
      setTimeout(() => setSuccess(''), 3000);
    } catch { /* surfaced via in-page state elsewhere */ }
    setLoading(false);
  };

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
        {t('settings.verification')}
      </h2>
      <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">{t('settings.verificationDesc')}</p>

      {status === 'None' && (
        <div className="p-3 rounded-lg bg-stone-50 dark:bg-stone-800/50 border border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400 text-sm mb-4">
          {t('settings.verificationNone')}
        </div>
      )}
      {status === 'Pending' && (
        <div className="p-3 rounded-lg bg-yellow-50 dark:bg-yellow-500/10 border border-yellow-200 dark:border-yellow-500/30 text-yellow-600 dark:text-yellow-400 text-sm mb-4">
          {t('settings.verificationPending')}
        </div>
      )}
      {status === 'Approved' && (
        <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm mb-4">
          {t('settings.verificationApproved')}
        </div>
      )}
      {status === 'Denied' && (
        <div className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm mb-4">
          {t('settings.verificationDenied')}{deniedReason ? `: ${deniedReason}` : ''}
        </div>
      )}

      {canUpload && (
        <div className="flex flex-col gap-4">
          <ImageUpload
            onUpload={(url) => setDocumentUrl(url)}
            type="verifications"
            currentImage={documentUrl || undefined}
          />
          {success && (
            <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm">
              {success}
            </div>
          )}
          <Button
            variant="primary"
            disabled={!documentUrl || loading}
            loading={loading}
            onClick={handleSubmit}
          >
            {t('settings.uploadDocument')}
          </Button>
        </div>
      )}
    </GlassCard>
  );
}
