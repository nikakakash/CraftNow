'use client';

import { useEffect, useState } from 'react';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api, attemptRefresh } from '@/lib/api';
import { Modal } from '@/components/ui/Modal';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

/**
 * Mounts at the app root. If the authenticated user's JWT email claim is empty
 * — which only happens for legacy users who registered before email became
 * required — renders a non-dismissable modal that captures an email before
 * they can use anything else.
 *
 * Flow:
 *   1. User signs in with a stale token whose email claim is "" (or null).
 *   2. This gate notices `user.email` is empty, opens the modal.
 *   3. User types an email, submits.
 *   4. We PATCH /auth/profile with `{ email }` — server saves it.
 *   5. We call `/auth/refresh` to rotate in a fresh JWT that contains the new
 *      email claim, so the gate dismisses itself and stays dismissed across
 *      reloads.
 *
 * New signups always have a real email in the claim and never see this modal.
 */
export function EmailCaptureGate() {
  const { user } = useAuth();
  const { t } = useLanguage();

  const [value, setValue] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // Local override — once we've successfully submitted in this session, keep
  // the modal closed even if we haven't managed to refresh the token yet.
  const [justSaved, setJustSaved] = useState(false);

  // Reset local state whenever the user identity changes — e.g. after logout.
  useEffect(() => {
    setValue('');
    setError(null);
    setJustSaved(false);
  }, [user?.userId]);

  // Only gate real logged-in users whose email claim is empty. Admins are
  // explicitly seeded with an email so they should never trip this, but the
  // check is symmetric — if somehow an admin lands here, they can fix it too.
  const needsEmail = Boolean(user && !user.email && !justSaved);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (submitting) return;
    const trimmed = value.trim();
    // Defensive — the HTML type="email" + required attributes already cover
    // this, but surface a clear message if a form bypass slips through.
    if (!trimmed || !/^\S+@\S+\.\S+$/.test(trimmed)) {
      setError(t('emailGate.invalid') || 'Enter a valid email address');
      return;
    }

    setSubmitting(true);
    setError(null);
    try {
      await api.auth.updateProfile({ email: trimmed });
      // Rotate the JWT so the new email claim is in place. If refresh fails
      // (e.g. refresh token expired), we still dismiss via `justSaved` and
      // let the next natural auth action re-sync.
      await attemptRefresh();
      setJustSaved(true);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : t('emailGate.failed') || 'Failed to save. Try again.',
      );
    } finally {
      setSubmitting(false);
    }
  };

  if (!needsEmail) return null;

  return (
    <Modal
      isOpen
      // No onClose behaviour — the modal is intentionally non-dismissable.
      // The user must supply an email before they can interact with the app.
      onClose={() => { /* locked */ }}
      title={t('emailGate.title') || 'We need your email'}
    >
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <p className="text-[14px] leading-relaxed opacity-75">
          {t('emailGate.body') ||
            'We use email for password resets and important booking updates. Please add one to continue.'}
        </p>

        <Input
          label={t('register.email') || 'Email'}
          type="email"
          value={value}
          onChange={(e) => setValue(e.target.value)}
          placeholder="user@email.com"
          required
          autoFocus
        />

        {error && (
          <p role="alert" className="text-[12px]" style={{ color: '#D95B5B' }}>
            {error}
          </p>
        )}

        <Button type="submit" loading={submitting} disabled={submitting}>
          {t('emailGate.save') || 'Save and continue'}
        </Button>
      </form>
    </Modal>
  );
}
