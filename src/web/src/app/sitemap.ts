import type { MetadataRoute } from "next";
import { TRADE_SLUGS } from "@/lib/subcategories";

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL ?? "https://craftnow.ge";

export default function sitemap(): MetadataRoute.Sitemap {
  const now = new Date();

  const staticRoutes: MetadataRoute.Sitemap = [
    "",
    "/craftsmen",
    "/jobs",
    "/services",
    "/about",
    "/faq",
    "/contact",
    "/privacy",
    "/terms",
  ].map((p) => ({
    url: `${SITE_URL}${p}`,
    lastModified: now,
    changeFrequency: p === "" ? "daily" : "weekly",
    priority: p === "" ? 1 : 0.7,
  }));

  const serviceRoutes: MetadataRoute.Sitemap = Object.keys(TRADE_SLUGS).map(
    (slug) => ({
      url: `${SITE_URL}/services/${slug}`,
      lastModified: now,
      changeFrequency: "weekly",
      priority: 0.8,
    }),
  );

  // Per-trade craftsman landing pages (audit finding #12).
  const craftsmenTradeRoutes: MetadataRoute.Sitemap = Object.keys(TRADE_SLUGS).map(
    (slug) => ({
      url: `${SITE_URL}/craftsmen/trade/${slug}`,
      lastModified: now,
      changeFrequency: "weekly",
      priority: 0.8,
    }),
  );

  return [...staticRoutes, ...serviceRoutes, ...craftsmenTradeRoutes];
}
