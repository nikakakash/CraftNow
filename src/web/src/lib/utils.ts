export function formatGEL(amount: number): string {
  return `${amount.toFixed(2)} \u20BE`;
}

export function formatDate(iso: string): string {
  const date = new Date(iso);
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

export function timeAgo(iso: string): string {
  const now = Date.now();
  const then = new Date(iso).getTime();
  const seconds = Math.floor((now - then) / 1000);

  if (seconds < 60) return "\u10D0\u10EE\u10DA\u10D0\u10EE\u10D0\u10DC";
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} \u10EC\u10E3\u10D7\u10D8\u10E1 \u10EC\u10D8\u10DC`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours} \u10E1\u10D0\u10D0\u10D7\u10D8\u10E1 \u10EC\u10D8\u10DC`;
  const days = Math.floor(hours / 24);
  if (days < 30) return `${days} \u10D3\u10E6\u10D8\u10E1 \u10EC\u10D8\u10DC`;
  const months = Math.floor(days / 30);
  if (months < 12) return `${months} \u10D7\u10D5\u10D8\u10E1 \u10EC\u10D8\u10DC`;
  const years = Math.floor(months / 12);
  return `${years} \u10EC\u10DA\u10D8\u10E1 \u10EC\u10D8\u10DC`;
}

export function cn(...classes: (string | undefined | false | null)[]): string {
  return classes.filter(Boolean).join(" ");
}

export function imageUrl(url: string): string {
  if (url.startsWith("http")) return url;
  return `http://localhost:5000${url}`;
}
