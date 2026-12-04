import { QueryClient } from "@tanstack/react-query";
import { createRouter, rootRouteId } from "@tanstack/react-router";
import { describe, expect, it } from "vitest";

import { routeTree } from "@/routeTree.gen";
import { FEATURED_VIDEOS, PRODUCTS, SITE } from "@/lib/site";
import { ALL, PHOTOS, filterPhotos } from "@/lib/photos";
import { POSTS } from "@/lib/blog";

const leaf = (path: string) => {
  const router = createRouter({ routeTree, context: { queryClient: new QueryClient() } });
  return router.matchRoutes(path).at(-1)?.routeId;
};

describe("Menu pages", () => {
  it("has a page for fotos, blog, videos and each blog post", () => {
    expect(leaf("/fotos")).toBe("/fotos");
    expect(leaf("/blog")).toBe("/blog/");
    expect(leaf("/videos")).toBe("/videos");
    expect(leaf("/loja")).toBe("/loja");
    for (const p of POSTS) expect(leaf(`/blog/${p.slug}`)).toBe("/blog/$slug");
    expect(leaf("/fotos")).not.toBe(rootRouteId);
  });

  it("links Cultiva to the app login", () => {
    expect(SITE.cultivaUrl).toBe("https://jaimepimenta.com.br/cultiva/login");
  });

  it("highlights exactly 6 different videos, most viewed first", () => {
    expect(FEATURED_VIDEOS).toHaveLength(6);
    expect(new Set(FEATURED_VIDEOS.map((v) => v.id)).size).toBe(6);
    expect(FEATURED_VIDEOS[0]?.id).toBe("0v9G8YaGWgY");
  });

  it("filters photos by city and theme", () => {
    expect(filterPhotos(PHOTOS, ALL, ALL)).toHaveLength(PHOTOS.length);
    const parks = filterPhotos(PHOTOS, "São Paulo", "Parques e natureza");
    expect(parks.length).toBeGreaterThan(0);
    expect(parks.every((p) => p.city === "São Paulo" && p.theme === "Parques e natureza")).toBe(true);
    expect(filterPhotos(PHOTOS, "Lisboa", ALL)).toHaveLength(0);
  });
});
