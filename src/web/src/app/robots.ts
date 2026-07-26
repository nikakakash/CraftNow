import type { MetadataRoute } from "next";

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL ?? "https://craftnow.ge";

export default function robots(): MetadataRoute.Robots {
  return {
    rules: [
      {
        userAgent: "*",
        allow: "/",
        // Note: /auth/* is intentionally NOT disallowed — those pages carry a
        // `noindex` meta tag (see src/app/auth/layout.tsx), and blocking them
        // here would stop crawlers from seeing that tag. These entries are the
        // internal/account areas we don't want crawled at all.
        disallow: [
          "/admin/",
          "/dashboard/",
          "/settings/",
          "/messages/",
          "/favorites/",
          "/payments/",
        ],
      },
    ],
    sitemap: `${SITE_URL}/sitemap.xml`,
    host: SITE_URL,
  };
}
