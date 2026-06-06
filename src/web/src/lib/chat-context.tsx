'use client';

import { createContext, useContext, useState, useEffect, useCallback, useRef, type ReactNode } from 'react';
import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { useAuth } from './auth-context';
import { api, getValidAccessToken, ApiError, AUTH_LOGOUT_EVENT } from './api';
import { API_BASE } from './constants';
import type { MessageDto, NotificationDto } from './types';

interface ChatContextType {
  unreadCount: number;
  refreshUnread: () => void;
  onMessageReceived: (callback: (message: MessageDto) => void) => () => void;
  notificationUnreadCount: number;
  refreshNotifications: () => void;
  onNotificationReceived: (callback: (n: NotificationDto) => void) => () => void;
}

const ChatContext = createContext<ChatContextType | null>(null);

export function ChatProvider({ children }: { children: ReactNode }) {
  const { user, token } = useAuth();
  const [unreadCount, setUnreadCount] = useState(0);
  const [notificationUnreadCount, setNotificationUnreadCount] = useState(0);
  const connectionRef = useRef<HubConnection | null>(null);
  const callbacksRef = useRef<Set<(msg: MessageDto) => void>>(new Set());
  const notificationCallbacksRef = useRef<Set<(n: NotificationDto) => void>>(new Set());
  // Polling cooldown: when a refresh hits 429, every poll is paused until
  // this timestamp passes. Tunes itself to the server's signal — apiFetch
  // already auto-retries small Retry-After values, so by the time a 429
  // bubbles up here the wait is non-trivial. 60s default matches the
  // global limiter window.
  const pollCooldownUntilRef = useRef(0);

  const noteRateLimited = (where: string, err: unknown) => {
    if (err instanceof ApiError && err.status === 429) {
      pollCooldownUntilRef.current = Date.now() + 60_000;
      console.warn(`[chat] ${where} hit rate limit; pausing polling for 60s`);
    } else {
      console.warn(`[chat] ${where} failed:`, err);
    }
  };

  const refreshUnread = useCallback(() => {
    if (user && token) {
      // L4: surface the failure rather than silently swallowing it. Polled
      // every 30s so a broken endpoint would otherwise go unnoticed; keeping
      // the promise chain alive still avoids an unhandled-rejection warning.
      api.messages.unreadCount()
        .then(data => setUnreadCount(data.count))
        .catch(err => noteRateLimited('unread-count refresh', err));
    }
  }, [user, token]);

  const refreshNotifications = useCallback(() => {
    if (user && token) {
      api.notifications.unreadCount()
        .then(data => setNotificationUnreadCount(data.count))
        .catch(err => noteRateLimited('notification-count refresh', err));
    }
  }, [user, token]);

  // Connect to SignalR when user logs in
  useEffect(() => {
    if (!user || !token) {
      // Disconnect if logged out
      connectionRef.current?.stop();
      connectionRef.current = null;
      setUnreadCount(0);
      setNotificationUnreadCount(0);
      return;
    }

    // SignalR calls accessTokenFactory on every (re)connect. Use the
    // shared getValidAccessToken helper so it proactively refreshes if the
    // stored access token is expired or within 30s of expiring — otherwise
    // auto-reconnects after an hour of inactivity would 401 on negotiate.
    // If refresh itself fails, api.ts fires auth:expired which logs us out;
    // returning "" here lets SignalR fail fast rather than sending a bad token.
    const accessTokenFactory = async () => (await getValidAccessToken()) ?? '';

    // Quick guard for first-mount: if there's literally no stored token, skip
    // the whole connection attempt. accessTokenFactory would still handle this
    // correctly, but avoiding SignalR startup keeps the console quieter.
    const hasAnyToken =
      (typeof window !== 'undefined' && !!localStorage.getItem('token')) || !!token;
    if (!hasAnyToken) return;

    const baseUrl = API_BASE.replace('/api/v1', '');
    const connection = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/chat`, { accessTokenFactory })
      // Bounded retry sequence (ms). The default is to retry indefinitely
      // every ~25s, which spams the console forever during a sustained
      // backend outage. After ~40s of failed attempts we give up; a page
      // reload re-arms the connection. Same delays the SignalR docs
      // recommend for "give up after a few tries" patterns.
      .withAutomaticReconnect([0, 2_000, 10_000, 30_000])
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('ReceiveMessage', (message: MessageDto) => {
      callbacksRef.current.forEach(cb => cb(message));
      refreshUnread();
    });

    connection.on('NotificationReceived', (n: NotificationDto) => {
      notificationCallbacksRef.current.forEach(cb => cb(n));
      refreshNotifications();
    });

    // warn (not error) — SignalR's bounded auto-reconnect (above) handles
    // recovery for transient backend hiccups. Treating every failure as a
    // red `Console Error` overlay made benign startup-ordering issues look
    // like real bugs. Matches the L4 silent-catch cleanup convention.
    connection.start().catch(err => console.warn('[signalr] connection failed:', err));
    connectionRef.current = connection;

    // ── Long-term recovery ──────────────────────────────────────────────
    // withAutomaticReconnect handles brief network blips (4 tries over ~42s).
    // Once it gives up, the connection is permanently dead — bad for users
    // who lock their laptop, switch tabs, or lose Wi-Fi temporarily. These
    // handlers revive the connection when the user actually comes back.
    let disposed = false;

    // When auto-reconnect exhausts its retries, onclose fires. Schedule a
    // slower background retry so a page reload isn't required.
    connection.onclose(() => {
      if (disposed) return;
      console.warn('[signalr] connection closed after retries exhausted; will retry on visibility/online');
    });

    // Restart when the user tabs back in or un-locks the screen.
    const onVisible = () => {
      if (disposed) return;
      if (document.visibilityState !== 'visible') return;
      if (connection.state === 'Disconnected') {
        console.info('[signalr] tab visible — reconnecting');
        connection.start().catch(err => console.warn('[signalr] visibility reconnect failed:', err));
      }
      // Always refresh counts — even if connected, data may be stale.
      if (Date.now() >= pollCooldownUntilRef.current) {
        refreshUnread();
        refreshNotifications();
      }
    };

    // Restart when the browser regains network.
    const onOnline = () => {
      if (disposed) return;
      if (connection.state === 'Disconnected') {
        console.info('[signalr] network online — reconnecting');
        connection.start().catch(err => console.warn('[signalr] online reconnect failed:', err));
      }
    };

    document.addEventListener('visibilitychange', onVisible);
    window.addEventListener('online', onOnline);

    refreshUnread();
    refreshNotifications();

    // Cooldown-aware tick: skip if we're inside the post-429 quiet period.
    // Set by noteRateLimited; clears itself just by time passing. Saves
    // ~4 wasted requests per minute during a 429 streak.
    const interval = setInterval(() => {
      if (Date.now() < pollCooldownUntilRef.current) return;
      refreshUnread();
      refreshNotifications();
    }, 30000);

    return () => {
      disposed = true;
      clearInterval(interval);
      document.removeEventListener('visibilitychange', onVisible);
      window.removeEventListener('online', onOnline);
      connection.stop();
    };
  }, [user, token, refreshUnread, refreshNotifications]);

  const onMessageReceived = useCallback((callback: (msg: MessageDto) => void) => {
    callbacksRef.current.add(callback);
    return () => { callbacksRef.current.delete(callback); };
  }, []);

  const onNotificationReceived = useCallback((callback: (n: NotificationDto) => void) => {
    notificationCallbacksRef.current.add(callback);
    return () => { notificationCallbacksRef.current.delete(callback); };
  }, []);

  // M19: explicit logout should synchronously wipe unread counts so user B
  // logging in on the same device doesn't see user A's cached numbers between
  // the logout and the new connection spinning up.
  useEffect(() => {
    if (typeof window === 'undefined') return;
    const onLogout = () => {
      connectionRef.current?.stop();
      connectionRef.current = null;
      setUnreadCount(0);
      setNotificationUnreadCount(0);
      callbacksRef.current.clear();
      notificationCallbacksRef.current.clear();
    };
    window.addEventListener(AUTH_LOGOUT_EVENT, onLogout);
    return () => window.removeEventListener(AUTH_LOGOUT_EVENT, onLogout);
  }, []);

  return (
    <ChatContext.Provider value={{
      unreadCount, refreshUnread, onMessageReceived,
      notificationUnreadCount, refreshNotifications, onNotificationReceived,
    }}>
      {children}
    </ChatContext.Provider>
  );
}

export function useChat() {
  const ctx = useContext(ChatContext);
  if (!ctx) throw new Error('useChat must be used within ChatProvider');
  return ctx;
}
