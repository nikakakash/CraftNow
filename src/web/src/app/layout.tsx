import type { Metadata } from "next";
import {
  Noto_Sans_Georgian,
  Noto_Serif_Georgian,
  Instrument_Serif,
  Inter_Tight,
  JetBrains_Mono,
} from "next/font/google";
import { AuthProvider } from "@/lib/auth-context";
import { ChatProvider } from "@/lib/chat-context";
import { PresenceProvider } from "@/lib/presence-context";
import { LanguageProvider } from "@/lib/i18n";
import { ThemeProvider } from "@/lib/theme-context";
import { ToastProvider } from "@/components/ui/Toast";
import { Navbar } from "@/components/layout/Navbar";
import { FooterCn } from "@/components/layout/FooterCn";
import { NotificationToaster } from "@/components/layout/NotificationToaster";
import { GlobalErrorListeners } from "@/components/layout/GlobalErrorListeners";
import { ServiceWorkerRegistrar } from "@/components/layout/ServiceWorkerRegistrar";
import { EmailCaptureGate } from "@/components/auth/EmailCaptureGate";
import { CookieConsent } from "@/components/layout/CookieConsent";
import { cn } from "@/lib/utils";
import "./globals.css";

// Editorial-redesign font stack. Each is loaded with `variable` so global CSS
// can consume via `font-family: var(--font-xxx)`. `display: 'swap'` keeps text
// visible while webfonts download — acceptable for a bilingual site where the
// Georgian fallback covers KA users during the FOIT window.
const sans = Inter_Tight({
  subsets: ["latin", "latin-ext"],
  weight: ["400", "500", "600"],
  variable: "--font-sans",
  display: "swap",
});
const serif = Instrument_Serif({
  subsets: ["latin"],
  weight: "400",
  style: ["normal", "italic"],
  variable: "--font-serif",
  display: "swap",
});
const mono = JetBrains_Mono({
  subsets: ["latin"],
  weight: ["400", "500"],
  variable: "--font-mono",
  display: "swap",
});
const georgian = Noto_Sans_Georgian({
  subsets: ["georgian", "latin"],
  weight: ["400", "500", "600", "700"],
  variable: "--font-georgian",
  display: "swap",
});
// Serif Georgian for the italic-emphasis headlines when `body.lang-ka` is active.
// Instrument Serif is Latin-only; this is its Georgian-script counterpart.
const georgianSerif = Noto_Serif_Georgian({
  subsets: ["georgian", "latin"],
  weight: ["400", "500"],
  variable: "--font-georgian-serif",
  display: "swap",
});

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL ?? "https://craftnow.ge";

export const metadata: Metadata = {
  metadataBase: new URL(SITE_URL),
  title: {
    default: "CraftNow — იპოვე საუკეთესო ხელოსანი",
    template: "%s | CraftNow",
  },
  description:
    "იპოვეთ საუკეთესო ხელოსანი საქართველოში — სანტექნიკი, ელექტრიკი, ხის ოსტატი",
  keywords: [
    "CraftNow",
    "ხელოსანი",
    "ხელოსანი თბილისი",
    "სანტექნიკი",
    "ელექტრიკი",
    "ხის ოსტატი",
    "craftsman Georgia",
    "plumber Tbilisi",
    "electrician Tbilisi",
  ],
  authors: [{ name: "CraftNow" }],
  openGraph: {
    type: "website",
    locale: "ka_GE",
    alternateLocale: ["en_US", "ru_RU"],
    url: SITE_URL,
    siteName: "CraftNow",
    title: "CraftNow — იპოვე საუკეთესო ხელოსანი",
    description:
      "იპოვეთ საუკეთესო ხელოსანი საქართველოში — სანტექნიკი, ელექტრიკი, ხის ოსტატი",
    images: [
      {
        url: "/og-image.png",
        width: 1200,
        height: 630,
        alt: "CraftNow",
      },
    ],
  },
  twitter: {
    card: "summary_large_image",
    title: "CraftNow",
    description: "Find trusted craftsmen in Georgia.",
    images: ["/og-image.png"],
  },
  icons: {
    icon: [
      { url: "/favicon.ico" },
      { url: "/icon-192.png", sizes: "192x192", type: "image/png" },
      { url: "/icon-512.png", sizes: "512x512", type: "image/png" },
    ],
    apple: "/icon-192.png",
  },
  manifest: "/manifest.webmanifest",
  robots: {
    index: true,
    follow: true,
    googleBot: { index: true, follow: true, "max-image-preview": "large" },
  },
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html
      lang="ka"
      className={cn(
        "h-full antialiased",
        sans.variable,
        serif.variable,
        mono.variable,
        georgian.variable,
        georgianSerif.variable,
      )}
      suppressHydrationWarning
    >
      <body className="min-h-screen flex flex-col">
        <ThemeProvider>
          <LanguageProvider>
            <ToastProvider>
              <AuthProvider>
                <ChatProvider>
                  <PresenceProvider>
                    <Navbar />
                  <NotificationToaster />
                  <main className="flex-1 pt-16">{children}</main>
                  <FooterCn />
                  <ServiceWorkerRegistrar />
                  {/* Catches unhandled promise rejections + window errors that
                      React's error boundary (app/error.tsx) doesn't see.
                      Renders nothing; just hooks console + future telemetry. */}
                  <GlobalErrorListeners />
                  {/* Blocks legacy users (no email claim in their JWT) from
                      interacting with the app until they supply an email.
                      No-ops for new signups and for unauthenticated visitors. */}
                  <EmailCaptureGate />
                  <CookieConsent />
                  </PresenceProvider>
                </ChatProvider>
              </AuthProvider>
            </ToastProvider>
          </LanguageProvider>
        </ThemeProvider>
      </body>
    </html>
  );
}
