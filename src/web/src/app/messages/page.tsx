'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { useChat } from '@/lib/chat-context';
import { api } from '@/lib/api';
import { getInitials, timeAgo, imageUrl } from '@/lib/utils';
import { GlassCard } from '@/components/ui/GlassCard';
import { Spinner } from '@/components/ui/Spinner';
import type { ConversationDto } from '@/lib/types';

export default function MessagesPage() {
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const { t, locale } = useLanguage();
  const { onMessageReceived, refreshUnread } = useChat();

  const [conversations, setConversations] = useState<ConversationDto[]>([]);
  const [loading, setLoading] = useState(true);

  const fetchConversations = () => {
    api.messages.conversations()
      .then(data => {
        setConversations(data);
        setLoading(false);
      })
      .catch(() => setLoading(false));
  };

  useEffect(() => {
    if (!authLoading && !user) {
      router.push('/auth/login');
      return;
    }
    if (user) {
      fetchConversations();
    }
  }, [user, authLoading, router]);

  // Real-time: refresh list when new message arrives
  useEffect(() => {
    const unsub = onMessageReceived(() => {
      fetchConversations();
    });
    return unsub;
  }, [onMessageReceived]);

  if (authLoading || (!user && !authLoading)) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  return (
    <div className="min-h-screen py-8 px-4 max-w-3xl mx-auto">
      <h1 className="text-2xl md:text-3xl font-bold mb-8 text-stone-900 dark:text-stone-100 animate-fade-in">
        {t('messages.title')}
      </h1>

      {loading ? (
        <div className="flex justify-center py-20">
          <Spinner size="lg" />
        </div>
      ) : conversations.length === 0 ? (
        <div className="flex flex-col items-center justify-center py-20 animate-fade-in">
          <svg xmlns="http://www.w3.org/2000/svg" className="w-16 h-16 text-stone-400 dark:text-stone-500 mb-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
          </svg>
          <p className="text-stone-500 dark:text-stone-400 text-lg">{t('messages.noMessages')}</p>
        </div>
      ) : (
        <div className="flex flex-col gap-3 animate-slide-up">
          {conversations.map((conv) => (
            <GlassCard
              key={conv.id}
              className="p-4 cursor-pointer transition-all duration-200 hover:border-amber-500/30"
              onClick={() => router.push(`/messages/${conv.otherUserId}`)}
            >
              <div className="flex items-center gap-4">
                {/* Avatar */}
                {conv.otherUserPhoto ? (
                  <img
                    src={imageUrl(conv.otherUserPhoto)}
                    alt=""
                    className="w-12 h-12 rounded-full object-cover shrink-0"
                  />
                ) : (
                  <div className="w-12 h-12 rounded-full bg-gradient-to-br from-amber-500 to-red-500 flex items-center justify-center text-white font-bold text-sm shrink-0">
                    {getInitials(conv.otherUserName)}
                  </div>
                )}

                {/* Content */}
                <div className="flex-1 min-w-0">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-stone-900 dark:text-stone-100 font-medium truncate">
                      {conv.otherUserName}
                    </span>
                    <span className="text-stone-400 dark:text-stone-500 text-xs shrink-0">
                      {timeAgo(conv.lastMessageAt, locale)}
                    </span>
                  </div>
                  {conv.lastMessage && (
                    <p className="text-stone-500 dark:text-stone-400 text-sm mt-1 truncate">
                      {conv.lastMessage}
                    </p>
                  )}
                </div>

                {/* Unread badge */}
                {conv.unreadCount > 0 && (
                  <span className="w-6 h-6 bg-amber-500 rounded-full text-white text-xs font-bold flex items-center justify-center shrink-0">
                    {conv.unreadCount > 9 ? '9+' : conv.unreadCount}
                  </span>
                )}
              </div>
            </GlassCard>
          ))}
        </div>
      )}
    </div>
  );
}
