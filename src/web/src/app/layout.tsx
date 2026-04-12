import type { Metadata } from "next";
import { Noto_Sans_Georgian } from "next/font/google";
import { AuthProvider } from "@/lib/auth-context";
import { ChatProvider } from "@/lib/chat-context";
import { LanguageProvider } from "@/lib/i18n";
import { Navbar } from "@/components/layout/Navbar";
import { Footer } from "@/components/layout/Footer";
import { cn } from "@/lib/utils";
import "./globals.css";

const font = Noto_Sans_Georgian({
  subsets: ["georgian", "latin"],
  display: "swap",
});

export const metadata: Metadata = {
  title: "CraftNow — იპოვე საუკეთესო ხელოსანი",
  description:
    "იპოვეთ საუკეთესო ხელოსანი საქართველოში — სანტექნიკი, ელექტრიკი, ხის ოსტატი",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="ka" className="h-full antialiased">
      <body className={cn(font.className, "bg-navy-900 text-slate-100 min-h-screen flex flex-col")}>
        <LanguageProvider>
          <AuthProvider>
            <ChatProvider>
              <Navbar />
              <main className="flex-1 pt-16">{children}</main>
              <Footer />
            </ChatProvider>
          </AuthProvider>
        </LanguageProvider>
      </body>
    </html>
  );
}
