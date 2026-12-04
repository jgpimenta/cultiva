import { createFileRoute } from "@tanstack/react-router";
import { Hero } from "@/components/landing/Hero";
import { Problem } from "@/components/landing/Problem";
import { Solution } from "@/components/landing/Solution";
import { HowItWorks } from "@/components/landing/HowItWorks";
import { Gallery } from "@/components/landing/Gallery";
import { Videos } from "@/components/landing/Videos";
import { Faq } from "@/components/landing/Faq";
import { Shop } from "@/components/landing/Shop";
import { FinalCta } from "@/components/landing/FinalCta";
import { SHOW } from "@/lib/site";

const TITLE = "Por Aí com Jaime";
const DESCRIPTION =
  "Vídeos reais de São Paulo e viagens: como é o lugar, quanto custa e como chegar. Dicas no YouTube.";

export const Route = createFileRoute("/")({
  head: () => ({
    meta: [
      { title: TITLE },
      { name: "description", content: DESCRIPTION },
      { property: "og:title", content: TITLE },
      { property: "og:description", content: DESCRIPTION },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: Index,
});

export function Index() {
  return (
    <main>
      <Hero />
      <Problem />
      <Solution />
      <HowItWorks />
      <Gallery />
      <Videos />
      {SHOW.shop && <Shop />}
      <Faq />
      <FinalCta />
    </main>
  );
}
