import type { Metadata } from "next";
import { Noto_Sans_Georgian } from "next/font/google";
import { AuthProvider } from "@/lib/auth-context";
import { ChatProvider } from "@/lib/chat-context";
import { PresenceProvider } from "@/lib/presence-context";
import { LanguageProvider } from "@/lib/i18n";
import { ThemeProvider } from "@/lib/theme-context";
import { Navbar } from "@/components/layout/Navbar";
import { Footer } from "@/components/layout/Footer";
import { ServiceWorkerRegistrar } from "@/components/layout/ServiceWorkerRegistrar";
import { cn } from "@/lib/utils";
import "./globals.css";

const font = Noto_Sans_Georgian({
  subsets: ["georgian", "latin"],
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
    <html lang="ka" className="h-full antialiased" suppressHydrationWarning>
      <body className={cn(font.className, "bg-[#FFFDF7] dark:bg-stone-950 text-stone-700 dark:text-stone-300 min-h-screen flex flex-col transition-colors duration-200")}>
        <ThemeProvider>
          <LanguageProvider>
            <AuthProvider>
              <ChatProvider>
                <PresenceProvider>
                  <Navbar />
                  <main className="flex-1 pt-16">{children}</main>
                  <Footer />
                  <ServiceWorkerRegistrar />
                </PresenceProvider>
              </ChatProvider>
            </AuthProvider>
          </LanguageProvider>
        </ThemeProvider>
      </body>
    </html>
  );
}
