'use client';

import { createContext, useContext, useState, useEffect, useCallback, useRef, type ReactNode } from 'react';
import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { useAuth } from './auth-context';
import { api } from './api';
import { API_BASE } from './constants';
import type { MessageDto } from './types';

interface ChatContextType {
  unreadCount: number;
  refreshUnread: () => void;
  onMessageReceived: (callback: (message: MessageDto) => void) => () => void;
}

const ChatContext = createContext<ChatContextType | null>(null);

export function ChatProvider({ children }: { children: ReactNode }) {
  const { user, token } = useAuth();
  const [unreadCount, setUnreadCount] = useState(0);
  const connectionRef = useRef<HubConnection | null>(null);
  const callbacksRef = useRef<Set<(msg: MessageDto) => void>>(new Set());

  const refreshUnread = useCallback(() => {
    if (user && token) {
      api.messages.unreadCount().then(data => setUnreadCount(data.count)).catch(() => {});
    }
  }, [user, token]);

  // Connect to SignalR when user logs in
  useEffect(() => {
    if (!user || !token) {
      // Disconnect if logged out
      connectionRef.current?.stop();
      connectionRef.current = null;
      setUnreadCount(0);
      return;
    }

    // Build the hub URL - replace /api/v1 with empty to get base URL
    const baseUrl = API_BASE.replace('/api/v1', '');
    const connection = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/chat?access_token=${token}`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('ReceiveMessage', (message: MessageDto) => {
      // Notify all registered callbacks
      callbacksRef.current.forEach(cb => cb(message));
      // Refresh unread count
      refreshUnread();
    });

    connection.start().catch(err => console.error('SignalR connection failed:', err));
    connectionRef.current = connection;

    // Fetch initial unread count
    refreshUnread();

    // Poll unread count every 30 seconds as backup
    const interval = setInterval(refreshUnread, 30000);

    return () => {
      clearInterval(interval);
      connection.stop();
    };
  }, [user, token, refreshUnread]);

  const onMessageReceived = useCallback((callback: (msg: MessageDto) => void) => {
    callbacksRef.current.add(callback);
    return () => { callbacksRef.current.delete(callback); };
  }, []);

  return (
    <ChatContext.Provider value={{ unreadCount, refreshUnread, onMessageReceived }}>
      {children}
    </ChatContext.Provider>
  );
}

export function useChat() {
  const ctx = useContext(ChatContext);
  if (!ctx) throw new Error('useChat must be used within ChatProvider');
  return ctx;
}
