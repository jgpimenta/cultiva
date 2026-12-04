import { useState } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { Play, Youtube } from "lucide-react";
import { Button } from "@/components/ui/button";
import { PageIntro } from "@/components/site/PageIntro";
import { FEATURED_VIDEOS, SITE, videoEmbed, videoThumb } from "@/lib/site";
import { cn } from "@/lib/utils";

const TITLE = "Vídeos em destaque — Por Aí com Jaime";
const DESCRIPTION = "Os vídeos favoritos do canal: Rodoviária do Tietê, Bom Retiro, transporte em SP, Mercadão e mais.";

export const Route = createFileRoute("/videos")({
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
  component: VideosPage,
});

function VideosPage() {
  const [activeId, setActiveId] = useState(FEATURED_VIDEOS[0]?.id ?? "");
  const active = FEATURED_VIDEOS.find((v) => v.id === activeId);

  return (
    <main>
      <PageIntro eyebrow="Vídeos" title={<>Os mais vistos <span className="highlight">do canal.</span></>}>
        Comece por estes. Toque em um vídeo para assistir aqui.
      </PageIntro>

      <div className="mx-auto max-w-6xl px-5 pb-20">
        <div id="player" className="scroll-mt-24 overflow-hidden rounded-3xl border-2 border-ink bg-ink shadow-pop">
          <div className="aspect-video">
            <iframe
              key={activeId}
              src={videoEmbed(activeId)}
              title={active?.title ?? "Vídeo"}
              allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
              allowFullScreen
              className="h-full w-full"
            />
          </div>
          {active && (
            <div className="flex flex-col gap-3 p-5 text-ink-foreground sm:flex-row sm:items-center sm:justify-between">
              <div>
                <p className="eyebrow text-ink-foreground/60">📍 {active.place}</p>
                <h2 className="mt-1 text-xl font-bold md:text-2xl">{active.title}</h2>
              </div>
              <Button asChild variant="sun" size="pill" className="w-fit shrink-0">
                <a href={SITE.subscribeUrl} target="_blank" rel="noreferrer">
                  <Youtube /> Inscrever-se
                </a>
              </Button>
            </div>
          )}
        </div>

        <ul className="mt-10 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {FEATURED_VIDEOS.map((v, i) => {
            const isActive = v.id === activeId;
            return (
              <li key={v.id}>
                <button
                  type="button"
                  onClick={() => {
                    setActiveId(v.id);
                    document.getElementById("player")?.scrollIntoView({ behavior: "smooth" });
                  }}
                  aria-pressed={isActive}
                  className={cn(
                    "group flex h-full w-full flex-col overflow-hidden rounded-2xl border-2 border-ink bg-card text-left transition-transform hover:-translate-y-1",
                    isActive ? "shadow-pop-sun" : "shadow-pop",
                  )}
                >
                  <div className="relative aspect-video overflow-hidden bg-ink">
                    <img src={videoThumb(v.id)} alt="" loading="lazy" className="h-full w-full scale-[1.34] object-cover" />
                    <span className="absolute left-3 top-3 rounded-full bg-primary px-2.5 py-1 font-display text-sm font-extrabold text-primary-foreground">
                      #{i + 1}
                    </span>
                    <span className="absolute inset-0 grid place-items-center">
                      <span className="grid size-12 place-items-center rounded-full bg-signal text-signal-foreground shadow-soft transition-transform group-hover:scale-110">
                        <Play className="size-5 fill-current" />
                      </span>
                    </span>
                    {isActive && (
                      <span className="absolute bottom-3 right-3 rounded-full bg-ink px-2.5 py-1 text-xs font-bold text-ink-foreground">
                        Tocando
                      </span>
                    )}
                  </div>
                  <div className="p-4">
                    <p className="eyebrow text-muted-foreground">📍 {v.place}</p>
                    <h3 className="mt-1.5 font-bold leading-snug">{v.title}</h3>
                  </div>
                </button>
              </li>
            );
          })}
        </ul>

        <div className="mt-12 text-center">
          <Button asChild variant="ink" size="xl">
            <a href={SITE.youtubeUrl} target="_blank" rel="noreferrer">
              <Youtube /> Ver todos os vídeos no canal
            </a>
          </Button>
        </div>
      </div>
    </main>
  );
}
