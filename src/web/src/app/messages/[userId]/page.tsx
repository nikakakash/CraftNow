'use client';

import { useState, useEffect, useRef, useCallback } from 'react';
import { useParams, useRouter } from 'next/navigation';
import Link from 'next/link';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { useChat } from '@/lib/chat-context';
import { api } from '@/lib/api';
import { getInitials, imageUrl } from '@/lib/utils';
import { Spinner } from '@/components/ui/Spinner';
import type { MessageDto } from '@/lib/types';

function formatMessageTime(iso: string): string {
  const normalized = iso.endsWith('Z') || iso.includes('+') ? iso : iso + 'Z';
  const date = new Date(normalized);
  const now = new Date();
  const isToday = date.toDateString() === now.toDateString();

  const time = date.toLocaleTimeString('ka-GE', { hour: '2-digit', minute: '2-digit' });

  if (isToday) return time;

  const yesterday = new Date(now);
  yesterday.setDate(yesterday.getDate() - 1);
  if (date.toDateString() === yesterday.toDateString()) {
    return `Yesterday ${time}`;
  }

  return `${date.toLocaleDateString('ka-GE', { day: 'numeric', month: 'short' })} ${time}`;
}

export default function ChatPage() {
  const params = useParams<{ userId: string }>();
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const { t } = useLanguage();
  const { onMessageReceived, refreshUnread } = useChat();

  const [messages, setMessages] = useState<MessageDto[]>([]);
  const [conversationId, setConversationId] = useState<string | null>(null);
  const [otherUserName, setOtherUserName] = useState('');
  const [otherUserPhoto, setOtherUserPhoto] = useState<string | undefined>();
  const [loading, setLoading] = useState(true);
  const [inputText, setInputText] = useState('');
  const [sending, setSending] = useState(false);

  const messagesEndRef = useRef<HTMLDivElement>(null);
  const messagesContainerRef = useRef<HTMLDivElement>(null);
  const textareaRef = useRef<HTMLTextAreaElement>(null);

  const scrollToBottom = useCallback(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, []);

  // Fetch conversation on mount
  useEffect(() => {
    if (!authLoading && !user) {
      router.push('/auth/login');
      return;
    }
    if (!user || !params.userId) return;

    setLoading(true);
    api.messages.conversation(params.userId)
      .then(data => {
        setMessages(data.messages);
        setConversationId(data.conversationId);
        setLoading(false);

        // Try to get the other user's name from the messages
        const otherMsg = data.messages.find(m => m.senderId !== user.userId);
        if (otherMsg) {
          setOtherUserName(otherMsg.senderName);
        }

        // Mark as read
        if (data.conversationId) {
          api.messages.markAsRead(data.conversationId).then(() => refreshUnread()).catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });
        }
      })
      .catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); setLoading(false); });

    // Also try to fetch craftsman info for the name/photo
    api.craftsmen.get(params.userId)
      .then(craftsman => {
        setOtherUserName(craftsman.fullName);
        if (craftsman.profilePhotoUrl) setOtherUserPhoto(craftsman.profilePhotoUrl);
      })
      .catch(() => {});
  }, [user, authLoading, params.userId, router, refreshUnread]);

  // Auto-scroll on messages change
  useEffect(() => {
    scrollToBottom();
  }, [messages, scrollToBottom]);

  // Real-time: listen for incoming messages
  useEffect(() => {
    const unsub = onMessageReceived((msg: MessageDto) => {
      if (msg.senderId === params.userId) {
        setMessages(prev => [...prev, msg]);
        // Mark as read immediately
        if (conversationId) {
          api.messages.markAsRead(conversationId).then(() => refreshUnread()).catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });
        }
      }
    });
    return unsub;
  }, [onMessageReceived, params.userId, conversationId, refreshUnread]);

  const handleSend = async () => {
    const content = inputText.trim();
    if (!content || sending || !params.userId) return;

    setSending(true);
    setInputText('');

    // Optimistic update
    const optimisticMsg: MessageDto = {
      id: crypto.randomUUID(),
      senderId: user!.userId,
      senderName: user!.fullName,
      content,
      createdAt: new Date().toISOString(),
      isRead: false,
    };
    setMessages(prev => [...prev, optimisticMsg]);

    try {
      const sent = await api.messages.send({ recipientId: params.userId, content });
      // Replace optimistic message with real one
      setMessages(prev => prev.map(m => m.id === optimisticMsg.id ? sent : m));
      if (!conversationId && sent) {
        // Re-fetch to get the conversationId
        api.messages.conversation(params.userId).then(data => {
          setConversationId(data.conversationId);
        }).catch((e) => { if (process.env.NODE_ENV === 'development') console.error(e); });
      }
    } catch {
      // Remove optimistic message on failure
      setMessages(prev => prev.filter(m => m.id !== optimisticMsg.id));
      setInputText(content);
    } finally {
      setSending(false);
      textareaRef.current?.focus();
    }
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      handleSend();
    }
  };

  if (authLoading || (!user && !authLoading)) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  return (
    <div className="flex flex-col max-w-3xl mx-auto" style={{ height: 'calc(100vh - 4rem)' }}>
      {/* Header */}
      <div className="shrink-0 bg-white dark:bg-stone-800/80 border-b border-[#e8e2d6] dark:border-stone-800 px-4 py-3">
        <div className="flex items-center gap-3">
          <Link
            href="/messages"
            className="text-stone-500 dark:text-stone-400 hover:text-stone-900 dark:hover:text-stone-100 transition-colors text-sm shrink-0"
          >
            {t('messages.backToMessages')}
          </Link>
          <div className="w-px h-6 bg-stone-300 dark:bg-stone-700" />
          {otherUserPhoto ? (
            <img
              src={imageUrl(otherUserPhoto)}
              alt=""
              className="w-8 h-8 rounded-full object-cover shrink-0"
            />
          ) : otherUserName ? (
            <div className="w-8 h-8 rounded-full bg-gradient-to-br from-amber-500 to-red-500 flex items-center justify-center text-white font-bold text-xs shrink-0">
              {getInitials(otherUserName)}
            </div>
          ) : null}
          <span className="text-stone-900 dark:text-stone-100 font-medium truncate">
            {otherUserName || t('messages.title')}
          </span>
        </div>
      </div>

      {/* Messages area */}
      {loading ? (
        <div className="flex-1 flex items-center justify-center">
          <Spinner size="lg" />
        </div>
      ) : (
        <div
          ref={messagesContainerRef}
          className="flex-1 overflow-y-auto px-4 py-6 space-y-3"
          style={{ minHeight: 0 }}
        >
          {messages.length === 0 && (
            <div className="flex flex-col items-center justify-center py-20">
              <p className="text-stone-400 dark:text-stone-500 text-sm">{t('messages.startConversation')}</p>
            </div>
          )}

          {messages.map((msg) => {
            const isOwn = msg.senderId === user!.userId;
            // M11: system messages (platform broadcasts like verification
            // approve/deny) render centered with distinct styling so users
            // don't mistake them for personal DMs. The reply input is
            // blocked below when any system message is present.
            if (msg.isSystem) {
              return (
                <div key={msg.id} className="flex justify-center">
                  <div
                    className="max-w-[85%] rounded-xl px-4 py-3 text-center"
                    style={{
                      background: 'rgba(201, 99, 66, 0.08)',
                      border: '1px solid rgba(201, 99, 66, 0.3)',
                    }}
                  >
                    <div
                      className="font-mono text-[10px] uppercase tracking-[0.08em] mb-1.5"
                      style={{ color: 'var(--accent)', opacity: 0.8 }}
                    >
                      CraftNow · System
                    </div>
                    <p className="text-sm whitespace-pre-wrap break-words text-stone-900 dark:text-stone-100">
                      {msg.content}
                    </p>
                    <p className="text-[10px] mt-1.5 text-stone-400 dark:text-stone-500">
                      {formatMessageTime(msg.createdAt)}
                    </p>
                  </div>
                </div>
              );
            }
            return (
              <div
                key={msg.id}
                className={`flex ${isOwn ? 'justify-end' : 'justify-start'}`}
              >
                <div
                  className={`max-w-[75%] rounded-2xl px-4 py-2.5 ${
                    isOwn
                      ? 'bg-stone-900 text-white'
                      : 'bg-white dark:bg-stone-800 border border-[#e8e2d6] dark:border-stone-700 text-stone-900 dark:text-stone-100'
                  }`}
                >
                  <p className="text-sm whitespace-pre-wrap break-words">{msg.content}</p>
                  <p
                    className={`text-[10px] mt-1 ${
                      isOwn ? 'text-stone-400' : 'text-stone-400 dark:text-stone-500'
                    }`}
                  >
                    {formatMessageTime(msg.createdAt)}
                  </p>
                </div>
              </div>
            );
          })}

          <div ref={messagesEndRef} />
        </div>
      )}

      {/* Input bar — M11: hidden when the conversation contains any system
          message. Presence of a system message means the counterpart is admin
          (admin → user is the only one-way broadcast surface), and users can't
          reply to admin through the normal chat flow — they use /contact. */}
      {messages.some((m) => m.isSystem) ? (
        <div
          className="shrink-0 px-4 py-4 text-center text-[12px] opacity-70 border-t"
          style={{ borderColor: 'var(--line-soft)' }}
        >
          {t('messages.systemReplyBlocked') ||
            'You can\'t reply to platform notifications here. Use the contact form for support.'}
        </div>
      ) : (
        <div className="shrink-0 bg-white dark:bg-stone-800/80 border-t border-[#e8e2d6] dark:border-stone-800 px-4 py-3">
          <div className="flex items-end gap-3">
            <textarea
              ref={textareaRef}
              value={inputText}
              onChange={(e) => setInputText(e.target.value)}
              onKeyDown={handleKeyDown}
              placeholder={t('messages.typeMessage')}
              rows={1}
              className="flex-1 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-xl px-4 py-2.5 text-sm text-stone-900 dark:text-stone-100 placeholder-stone-400 dark:placeholder:text-stone-500 resize-none focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-colors"
              style={{ maxHeight: '120px' }}
            />
            <button
              onClick={handleSend}
              disabled={!inputText.trim() || sending}
              className="shrink-0 w-10 h-10 bg-amber-500 hover:bg-amber-400 disabled:opacity-40 disabled:cursor-not-allowed rounded-xl flex items-center justify-center text-white transition-colors"
            >
              <svg xmlns="http://www.w3.org/2000/svg" className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 19l9 2-9-18-9 18 9-2zm0 0v-8" />
              </svg>
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
