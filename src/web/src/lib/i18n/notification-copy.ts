import type { NotificationDto } from '@/lib/types';
import type { TParams } from './language-context';

type TFn = (key: string, params?: TParams) => string;

export interface LocalizedNotification {
  title: string;
  body?: string;
}

/**
 * Render a notification's title/body in the viewer's current language.
 *
 * Known `credit.*` types are built from a translation key + the notification's
 * `metadata` (credits/balance), so they localize live when the user switches
 * language. Every other type falls back to the server-stored `title`/`body`
 * (booking/bid/review notifications are unaffected).
 */
export function localizeNotification(n: NotificationDto, t: TFn): LocalizedNotification {
  const m = n.metadata ?? {};
  switch (n.type) {
    case 'credit.purchase':
      return {
        title: t('notifications.creditPurchase.title'),
        body: t('notifications.creditPurchase.body', {
          credits: m.credits ?? 0,
          balance: m.balance ?? 0,
        }),
      };
    case 'credit.grant':
      return {
        title: t('notifications.creditGrant.title', { credits: m.credits ?? 0 }),
        body: n.body ?? undefined, // admin-supplied reason (free text)
      };
    case 'credit.deduct':
      return {
        title: t('notifications.creditDeduct.title', { credits: m.credits ?? 0 }),
        body: n.body ?? undefined,
      };
    default:
      return { title: n.title ?? '', body: n.body ?? undefined };
  }
}
