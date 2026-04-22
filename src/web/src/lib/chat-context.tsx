'use client';

import { createContext, useContext, useState, useEffect, useCallback, useRef, type ReactNode } from 'react';
import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { useAuth } from './auth-context';
import { api, getValidAccessToken, AUTH_LOGOUT_EVENT } from './api';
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

  const refreshUnread = useCallback(() => {
    if (user && token) {
      // L4: surface the failure rather than silently swallowing it. Polled
      // every 30s so a broken endpoint would otherwise go unnoticed; keeping
      // the promise chain alive still avoids an unhandled-rejection warning.
      api.messages.unreadCount()
        .then(data => setUnreadCount(data.count))
        .catch(err => console.warn('[chat] unread-count refresh failed:', err));
    }
  }, [user, token]);

  const refreshNotifications = useCallback(() => {
    if (user && token) {
      api.notifications.unreadCount()
        .then(data => setNotificationUnreadCount(data.count))
        .catch(err => console.warn('[chat] notification-count refresh failed:', err));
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
      .withAutomaticReconnect()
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

    connection.start().catch(err => console.error('SignalR connection failed:', err));
    connectionRef.current = connection;

    refreshUnread();
    refreshNotifications();

    const interval = setInterval(() => {
      refreshUnread();
      refreshNotifications();
    }, 30000);

    return () => {
      clearInterval(interval);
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
