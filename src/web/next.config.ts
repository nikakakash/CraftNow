import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "standalone",
  poweredByHeader: false,

  async headers() {
    const isDev = process.env.NODE_ENV === "development";
    const apiOrigin = process.env.NEXT_PUBLIC_API_URL
      ? new URL(process.env.NEXT_PUBLIC_API_URL).origin
      : "http://localhost:5000";
    const wsOrigin = apiOrigin.replace(/^http/, "ws");

    const csp = [
      `default-src 'self'`,
      `script-src 'self' 'unsafe-inline'${isDev ? " 'unsafe-eval'" : ""} https://static.cloudflareinsights.com`,
      `style-src 'self' 'unsafe-inline'`,
      `img-src 'self' ${apiOrigin} https://*.craftnow.ge https://images.unsplash.com https://*.tile.openstreetmap.org https://unpkg.com data: blob:`,
      `font-src 'self'`,
      `connect-src 'self' ${apiOrigin} ${wsOrigin} https://static.cloudflareinsights.com`,
      `frame-src https://maps.google.com https://www.google.com`,
      `object-src 'none'`,
      `base-uri 'self'`,
      `form-action 'self'`,
    ].join("; ");

    return [
      {
        source: "/(.*)",
        headers: [
          { key: "X-Content-Type-Options", value: "nosniff" },
          { key: "X-Frame-Options", value: "DENY" },
          { key: "X-DNS-Prefetch-Control", value: "on" },
          { key: "Referrer-Policy", value: "strict-origin-when-cross-origin" },
          {
            key: "Permissions-Policy",
            value: "camera=(), microphone=(), geolocation=(self)",
          },
          {
            key: "Strict-Transport-Security",
            value: "max-age=31536000; includeSubDomains; preload",
          },
          {
            key: "Content-Security-Policy",
            value: csp,
          },
        ],
      },
    ];
  },

  images: {
    remotePatterns: [
      {
        protocol: "http",
        hostname: "localhost",
        port: "5000",
        pathname: "/uploads/**",
      },
      {
        // R2 (cdn.craftnow.ge) serves uploads at {folder}/{guid}.ext — not under /uploads.
        protocol: "https",
        hostname: "*.craftnow.ge",
        pathname: "/**",
      },
      {
        protocol: "https",
        hostname: "images.unsplash.com",
      },
    ],
  },
};

export default nextConfig;
