'use client';

import { useEffect } from 'react';
import { useChat } from '@/lib/chat-context';
import { useToast } from '@/components/ui/Toast';
import { useLanguage } from '@/lib/i18n';
import { localizeNotification } from '@/lib/i18n/notification-copy';

/**
 * Headless. Listens for real-time notifications and pops a success toast for a
 * confirmed payment (`credit.purchase`) — a clearer visual cue than the bell
 * badge alone. Copy is localized to the viewer's current language.
 */
export function NotificationToaster() {
  const { onNotificationReceived } = useChat();
  const { showToast } = useToast();
  const { t } = useLanguage();

  useEffect(() => {
    return onNotificationReceived((n) => {
      if (n.type !== 'credit.purchase') return;
      const { title, body } = localizeNotification(n, t);
      // credit.purchase always has a body; the guard also narrows the type for showToast.
      if (!body) return;
      showToast({ variant: 'success', title, body });
    });
  }, [onNotificationReceived, showToast, t]);

  return null;
}
