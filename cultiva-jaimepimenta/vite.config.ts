
import { defineConfig } from "@lovable.dev/vite-tanstack-config";

export default defineConfig({
  tanstackStart: {
    server: { entry: "server" },

    prerender: {
      enabled: true,
      autoStaticPathsDiscovery: true,
    },

    pages: [
      {
        path: "/blog/ibirapuera-meio-dia",
        prerender: { enabled: true },
      },
      {
        path: "/blog/metro-de-sp-para-turistas",
        prerender: { enabled: true },
      },
    ],
  },
});

