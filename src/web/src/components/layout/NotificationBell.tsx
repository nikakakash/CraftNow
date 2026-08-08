'use client';

import { useEffect, useRef, useState } from 'react';
import Link from 'next/link';
import { Bell } from 'lucide-react';
import { api, AUTH_LOGOUT_EVENT } from '@/lib/api';
import { useChat } from '@/lib/chat-context';
import { useLanguage } from '@/lib/i18n';
import { localizeNotification } from '@/lib/i18n/notification-copy';
import { timeAgo } from '@/lib/utils';
import type { NotificationDto } from '@/lib/types';

export function NotificationBell() {
  const { t, locale } = useLanguage();
  const { notificationUnreadCount, refreshNotifications, onNotificationReceived } = useChat();
  const [open, setOpen] = useState(false);
  const [items, setItems] = useState<NotificationDto[]>([]);
  const [loading, setLoading] = useState(false);
  const panelRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    const unsubscribe = onNotificationReceived((n) => {
      setItems((prev) => [n, ...prev].slice(0, 50));
    });
    return unsubscribe;
  }, [onNotificationReceived]);

  // M19: wipe the cached notification list on explicit logout so user B
  // signing in on the same device doesn't see user A's toasts.
  useEffect(() => {
    if (typeof window === 'undefined') return;
    const onLogout = () => {
      setItems([]);
      setOpen(false);
    };
    window.addEventListener(AUTH_LOGOUT_EVENT, onLogout);
    return () => window.removeEventListener(AUTH_LOGOUT_EVENT, onLogout);
  }, []);

  useEffect(() => {
    if (!open) return;
    const handler = (e: MouseEvent) => {
      if (panelRef.current && !panelRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, [open]);

  const toggle = async () => {
    const next = !open;
    setOpen(next);
    if (next) {
      setLoading(true);
      try {
        const res = await api.notifications.list(30);
        setItems(res);
      } catch (e) {
        if (process.env.NODE_ENV === 'development') console.error(e);
      } finally {
        setLoading(false);
      }
    }
  };

  // Both of these mark-read calls are idempotent and can't be rejected for business
  // reasons, so the state flips first and only rolls back on an actual failure.
  // Waiting for the round-trip made the unread dot linger after a click.
  const markAll = async () => {
    const previous = items;
    setItems((prev) => prev.map((n) => ({ ...n, isRead: true })));
    try {
      await api.notifications.markAllRead();
      refreshNotifications();
    } catch (e) {
      setItems(previous);
      if (process.env.NODE_ENV === 'development') console.error(e);
    }
  };

  const markOne = async (n: NotificationDto) => {
    if (n.isRead) return;
    const previous = items;
    setItems((prev) => prev.map((x) => (x.id === n.id ? { ...x, isRead: true } : x)));
    try {
      await api.notifications.markRead(n.id);
      refreshNotifications();
    } catch (e) {
      setItems(previous);
      if (process.env.NODE_ENV === 'development') console.error(e);
    }
  };

  return (
    <div className="relative inline-flex" ref={panelRef}>
      <button
        onClick={toggle}
        className="relative p-2 text-stone-400 hover:text-white transition-colors"
        aria-label={t('notifications.title')}
      >
        <Bell className="w-5 h-5" />
        {notificationUnreadCount > 0 && (
          <span className="absolute top-0.5 right-0.5 min-w-[16px] h-4 px-1 text-[10px] font-bold bg-red-500 text-white rounded-full border-2 border-stone-900 flex items-center justify-center">
            {notificationUnreadCount > 9 ? '9+' : notificationUnreadCount}
          </span>
        )}
      </button>

      {open && (
        <div className="absolute right-0 mt-2 top-full w-[min(320px,calc(100vw-32px))] bg-white dark:bg-stone-900 border border-stone-200 dark:border-stone-700 rounded-xl shadow-lg overflow-hidden z-50">
          <div className="flex items-center justify-between px-4 py-3 border-b border-stone-200 dark:border-stone-800">
            <span className="font-semibold text-stone-900 dark:text-stone-100">
              {t('notifications.title')}
            </span>
            {items.some((n) => !n.isRead) && (
              <button
                onClick={markAll}
                className="text-xs text-amber-600 hover:text-amber-700 dark:text-amber-500"
              >
                {t('notifications.markAllRead')}
              </button>
            )}
          </div>

          <div className="max-h-96 overflow-y-auto">
            {loading && (
              <div className="px-4 py-6 text-center text-sm text-stone-500">
                {t('common.loading')}
              </div>
            )}
            {!loading && items.length === 0 && (
              <div className="px-4 py-8 text-center text-sm text-stone-500">
                {t('notifications.empty')}
              </div>
            )}
            {!loading && items.map((n) => {
              const { title, body } = localizeNotification(n, t);
              const inner = (
                <div
                  className={`px-4 py-3 border-b border-stone-100 dark:border-stone-800 hover:bg-stone-50 dark:hover:bg-stone-800/60 transition-colors cursor-pointer ${
                    !n.isRead ? 'bg-amber-50/40 dark:bg-amber-900/10' : ''
                  }`}
                >
                  <div className="flex items-start gap-2">
                    {!n.isRead && (
                      <span className="w-2 h-2 bg-amber-500 rounded-full mt-1.5 flex-shrink-0" />
                    )}
                    <div className="flex-1 min-w-0">
                      <p className="text-sm font-medium text-stone-900 dark:text-stone-100 truncate">
                        {title}
                      </p>
                      {body && (
                        <p className="text-xs text-stone-600 dark:text-stone-400 line-clamp-2 mt-0.5">
                          {body}
                        </p>
                      )}
                      <p className="text-[11px] text-stone-400 mt-1">
                        {timeAgo(n.createdAt, locale)}
                      </p>
                    </div>
                  </div>
                </div>
              );
              return n.link ? (
                <Link
                  key={n.id}
                  href={n.link}
                  onClick={() => { markOne(n); setOpen(false); }}
                  className="block"
                >
                  {inner}
                </Link>
              ) : (
                // L10 a11y: div-onClick is clickable but not keyboard-
                // reachable without these. No href → use role="button".
                <div
                  key={n.id}
                  role="button"
                  tabIndex={0}
                  onClick={() => markOne(n)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter' || e.key === ' ') {
                      e.preventDefault();
                      markOne(n);
                    }
                  }}
                >
                  {inner}
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}
