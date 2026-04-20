import type { MetadataRoute } from "next";

export default function manifest(): MetadataRoute.Manifest {
  return {
    name: "CraftNow",
    short_name: "CraftNow",
    description: "Find trusted craftsmen in Georgia",
    start_url: "/",
    display: "standalone",
    background_color: "#FFFDF7",
    theme_color: "#f59e0b",
    orientation: "portrait",
    lang: "ka",
    icons: [
      {
        src: "/icon-192.png",
        sizes: "192x192",
        type: "image/png",
        purpose: "any",
      },
      {
        src: "/icon-512.png",
        sizes: "512x512",
        type: "image/png",
        purpose: "maskable",
      },
    ],
    categories: ["business", "productivity"],
  };
}
