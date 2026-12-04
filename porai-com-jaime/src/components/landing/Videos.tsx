import { Instagram, Play, Youtube } from "lucide-react";
import { Button } from "@/components/ui/button";
import { PLACES, SITE, VIDEOS, videoThumb, videoUrl } from "@/lib/site";
const jaime = "/fotos/porai-ibirapuera.webp";

export function Videos() {
  return (
    <section id="videos" className="scroll-mt-20 bg-secondary">
      <div className="mx-auto max-w-6xl px-5 py-20 md:py-28">
        <div className="grid grid-cols-[minmax(0,1fr)] gap-4 md:flex md:items-end md:justify-between">
          <div className="min-w-0">
            <p className="eyebrow text-muted-foreground">Vídeos</p>
            <h2 className="mt-3 text-4xl font-extrabold leading-[1] md:text-6xl">Lugares para conhecer.</h2>
          </div>
          <Button asChild variant="line" size="pill" className="w-fit">
            <a href={SITE.youtubeUrl} target="_blank" rel="noreferrer">
              <Youtube /> Ver todos no canal
            </a>
          </Button>
        </div>

        <ul className="mt-10 grid gap-6 md:grid-cols-3">
          {VIDEOS.map((v) => (
            <li key={v.id}>
              <a
                href={videoUrl(v.id)}
                target="_blank"
                rel="noreferrer"
                className="group block h-full overflow-hidden rounded-2xl border-2 border-ink bg-card shadow-pop transition-transform hover:-translate-y-1"
              >
                <div className="relative aspect-video overflow-hidden bg-ink">
                  <img
                    src={videoThumb(v.id)}
                    alt=""
                    loading="lazy"
                    className="h-full w-full scale-[1.34] object-cover transition-transform duration-500 group-hover:scale-[1.42]"
                  />
                  <span className="absolute inset-0 grid place-items-center">
                    <span className="grid size-14 place-items-center rounded-full bg-signal text-signal-foreground shadow-soft transition-transform group-hover:scale-110">
                      <Play className="size-6 fill-current" />
                    </span>
                  </span>
                </div>
                <div className="p-5">
                  <p className="eyebrow text-muted-foreground">📍 {v.place}</p>
                  <h3 className="mt-2 text-lg font-bold leading-snug">{v.title}</h3>
                </div>
              </a>
            </li>
          ))}
        </ul>

        {/* Places already covered + who makes it */}
        <div className="mt-16 grid gap-8 md:grid-cols-[1.2fr_1fr] md:items-center">
          <div>
            <p className="eyebrow text-muted-foreground">Por onde já passei</p>
            <ul className="mt-4 flex flex-wrap gap-2">
              {PLACES.map((p) => (
                <li key={p} className="rounded-full border-2 border-ink bg-card px-4 py-2 text-sm font-bold">
                  {p}
                </li>
              ))}
            </ul>
          </div>
          <div className="flex items-center gap-4 rounded-2xl border-2 border-ink bg-card p-5 shadow-pop">
            <img
              src={jaime}
              alt="Jaime Pimenta"
              className="size-20 shrink-0 rounded-full border-2 border-ink object-cover object-left"
              loading="lazy"
            />
            <div className="min-w-0">
              <p className="font-display text-xl font-extrabold">Oi, eu sou o Jaime.</p>
              <p className="mt-1 text-sm leading-relaxed text-muted-foreground">
                Vivo a vida por aí, filmando, fotografando e mostrando lugares que eu gosto.
              </p>
              <a
                href={SITE.instagramUrl}
                target="_blank"
                rel="noreferrer"
                className="mt-2 inline-flex items-center gap-1.5 text-sm font-bold underline-offset-4 hover:underline"
              >
                <Instagram className="size-4" /> {SITE.instagramHandle}
              </a>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
