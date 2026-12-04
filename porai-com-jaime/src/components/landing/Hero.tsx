import { Link } from "@tanstack/react-router";
import { ArrowDown, BookOpen, MapPin, Play, Youtube } from "lucide-react";
import { Button } from "@/components/ui/button";
import { SITE } from "@/lib/site";
const jaime = "/fotos/porai-ibirapuera.webp";
const centro = "/fotos/role-centro.webp";

export function Hero() {
  return (
    <section id="topo" className="relative overflow-hidden">
      <div className="mx-auto grid max-w-6xl gap-12 px-5 pb-20 pt-10 lg:grid-cols-[1.15fr_0.85fr] lg:items-center lg:gap-10 lg:pb-28 lg:pt-16">
        <div className="animate-rise">
          <p className="eyebrow inline-flex items-center gap-2 rounded-full border-2 border-ink bg-card px-3 py-1.5">
            <MapPin className="size-3.5" /> SP • Viagens • Lugares
          </p>
          <h1 className="mt-6 text-[clamp(2.9rem,11vw,5.6rem)] font-extrabold leading-[0.92]">
            Veja o lugar <span className="highlight">antes de ir.</span>
          </h1>
          <p className="mt-6 max-w-md text-lg leading-relaxed text-muted-foreground md:text-xl">
            Vídeos reais mostrando como é cada lugar, quanto custa e como chegar. Tudo no
            YouTube.
          </p>
          <div className="mt-8 flex flex-wrap items-center gap-2 sm:flex-row sm:items-center">
            <Button asChild variant="sun" size="pill">
              <a href={SITE.youtubeUrl} target="_blank" rel="noreferrer">
                <Youtube /> Assistir no YouTube
              </a>
            </Button>
            <Button asChild variant="line" size="pill">
              <a href="#videos">
                Ver os vídeos <ArrowDown />
              </a>
            </Button>
            <Button asChild variant="line" size="pill">
              <Link to="/blog">
                <BookOpen /> Ler as dicas
              </Link>
            </Button>
          </div>
          <p className="mt-5 text-sm text-muted-foreground">
            Por {SITE.creator}
          </p>
        </div>

        {/* Visual: creator portrait + a video card "playing" a real place */}
        <div className="relative mx-auto w-full max-w-md md:max-w-none">
          <div
            className="animate-float relative aspect-square overflow-hidden rounded-3xl border-2 border-ink shadow-pop"
            style={{ ["--tilt" as string]: "2deg" }}
          >
            <img
              src={jaime}
              alt="Jaime Pimenta no Parque Ibirapuera com o logo por aí"
              className="h-full w-full object-cover"
              width={1080}
              height={1080}
            />
          </div>

          <a
            href={SITE.youtubeUrl}
            target="_blank"
            rel="noreferrer"
            className="group absolute -bottom-10 -left-2 w-[68%] overflow-hidden rounded-2xl border-2 border-ink bg-card shadow-pop transition-transform hover:-translate-y-1 sm:-left-8"
          >
            <div className="relative aspect-video">
              <img
                src={centro}
                alt="Largo do Paissandu, no centro de São Paulo"
                className="h-full w-full object-cover"
                loading="lazy"
              />
              <span className="absolute inset-0 grid place-items-center">
                <span className="grid size-12 place-items-center rounded-full bg-signal text-signal-foreground shadow-soft transition-transform group-hover:scale-110">
                  <Play className="size-5 fill-current" />
                </span>
              </span>
            </div>
            <div className="p-3">
              <p className="text-sm font-bold leading-snug">Rolê pelo centro de SP</p>
              <p className="mt-0.5 text-xs text-muted-foreground">Por Aí com Jaime</p>
            </div>
          </a>

          <div className="absolute -right-1 top-6 rotate-3 rounded-xl border-2 border-ink bg-primary px-3 py-2 text-xs font-bold text-primary-foreground shadow-pop-sm sm:-right-5">
            🚇 Como chegar: metrô
          </div>
        </div>
      </div>
    </section>
  );
}
