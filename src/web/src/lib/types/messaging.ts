export interface ConversationDto {
  id: string;
  otherUserId: string;
  otherUserName: string;
  otherUserPhoto?: string;
  lastMessage?: string;
  lastMessageAt: string;
  unreadCount: number;
}

export interface MessageDto {
  id: string;
  senderId: string;
  senderName: string;
  content: string;
  createdAt: string;
  isRead: boolean;
  /**
   * M11 — true when sent by admin via the verification flow (or any future
   * platform broadcast). Frontend renders these with distinct styling and
   * blocks replies — users can't DM admin through the normal chat UI.
   */
  isSystem?: boolean;
}

export interface SendMessageRequest {
  recipientId: string;
  content: string;
}

export interface NotificationDto {
  id: string;
  type: string;
  title: string;
  body?: string | null;
  link?: string | null;
  /** Feature-specific payload used with `type` to render localized copy. */
  metadata?: { credits?: number; balance?: number } | null;
  isRead: boolean;
  createdAt: string;
}
