export function formatGEL(amount: number): string {
  return `${amount.toFixed(2)} \u20BE`;
}

export function formatDate(iso: string): string {
  const normalized = iso.endsWith('Z') || iso.includes('+') ? iso : iso + 'Z';
  const date = new Date(normalized);
  return date.toLocaleDateString("ka-GE", {
    year: "numeric",
    month: "long",
    day: "numeric",
  });
}

export function getInitials(name: string): string {
  return name
    .split(" ")
    .map((w) => w.charAt(0))
    .join("")
    .toUpperCase();
}

export function timeAgo(iso: string, locale: 'ka' | 'en' | 'ru' = 'ka'): string {
  const now = Date.now();
  const normalized = iso.endsWith('Z') || iso.includes('+') ? iso : iso + 'Z';
  const then = new Date(normalized).getTime();
  const seconds = Math.floor((now - then) / 1000);

  if (locale === 'en') {
    if (seconds < 60) return 'just now';
    const minutes = Math.floor(seconds / 60);
    if (minutes < 60) return `${minutes}m ago`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `${hours}h ago`;
    const days = Math.floor(hours / 24);
    if (days < 30) return `${days}d ago`;
    const months = Math.floor(days / 30);
    if (months < 12) return `${months}mo ago`;
    const years = Math.floor(months / 12);
    return `${years}y ago`;
  }

  if (locale === 'ru') {
    if (seconds < 60) return 'только что';
    const minutes = Math.floor(seconds / 60);
    if (minutes < 60) return `${minutes} мин назад`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `${hours} ч назад`;
    const days = Math.floor(hours / 24);
    if (days < 30) return `${days} дн назад`;
    const months = Math.floor(days / 30);
    if (months < 12) return `${months} мес назад`;
    const years = Math.floor(months / 12);
    return `${years} г назад`;
  }

  if (seconds < 60) return 'ახლახან';
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} წუთის წინ`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours} საათის წინ`;
  const days = Math.floor(hours / 24);
  if (days < 30) return `${days} დღის წინ`;
  const months = Math.floor(days / 30);
  if (months < 12) return `${months} თვის წინ`;
  const years = Math.floor(months / 12);
  return `${years} წლის წინ`;
}

export function cn(...classes: (string | undefined | false | null)[]): string {
  return classes.filter(Boolean).join(" ");
}

import { API_ORIGIN } from "./constants";

export function imageUrl(url: string): string {
  if (url.startsWith("http")) return url;
  return `${API_ORIGIN}${url}`;
}
