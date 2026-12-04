import { Link } from "@tanstack/react-router";
import { ArrowUpRight, BookOpen, Youtube } from "lucide-react";
import { Button } from "@/components/ui/button";
import { SITE } from "@/lib/site";
const sunset = "/fotos/por-do-sol.webp";

export function FinalCta() {
  return (
    <>
      <section className="px-5 pb-20">
        <div className="relative mx-auto max-w-6xl overflow-hidden rounded-3xl border-2 border-ink bg-ink text-ink-foreground shadow-pop">
          <img src={sunset} alt="" loading="lazy" className="absolute inset-0 h-full w-full object-cover opacity-35" />
          <div className="relative px-6 py-16 text-center md:px-16 md:py-24">
            <h2 className="mx-auto max-w-3xl text-4xl font-extrabold leading-[1] md:text-7xl">
              Sua próxima viagem começa <span className="text-primary">aqui.</span>
            </h2>
            <p className="mx-auto mt-5 max-w-md text-lg text-ink-foreground/80">
              Escolha um lugar e veja como ele é antes de ir.
            </p>
            <div className="mt-9 flex flex-wrap items-center justify-center gap-2 sm:flex-row">
              <Button asChild variant="sun" size="pill">
                <a href={SITE.youtubeUrl} target="_blank" rel="noreferrer">
                  <Youtube /> Assistir no YouTube
                </a>
              </Button>
              <Button asChild variant="lineLight" size="pill">
                <Link to="/blog">
                  <BookOpen /> Ler as dicas
                </Link>
              </Button>
              <Button asChild variant="lineLight" size="pill">
                <a href={SITE.siteUrl} target="_blank" rel="noreferrer">
                  Visitar o site <ArrowUpRight />
                </a>
              </Button>
            </div>
            <p className="mt-5 text-sm text-ink-foreground/70">Leva 1 clique.</p>
          </div>
        </div>
      </section>
    </>
  );
}
