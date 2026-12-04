import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { ArrowUpRight, Menu, Youtube } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Sheet, SheetContent, SheetTitle, SheetTrigger } from "@/components/ui/sheet";
import { SITE } from "@/lib/site";
import { Wordmark } from "./Wordmark";

const NAV = [
  { to: "/", label: "Início" },
  { to: "/fotos", label: "Fotos" },
  { to: "/blog", label: "Blog" },
  { to: "/videos", label: "Vídeos" },
  { to: "/loja", label: "Loja" },
] as const;

const linkBase = "rounded-full px-3 py-2 text-sm font-bold transition-colors";

export function Header() {
  const [open, setOpen] = useState(false);

  return (
    <header className="sticky top-0 z-40 border-b border-border bg-background/85 backdrop-blur-md">
      <div className="mx-auto flex max-w-6xl items-center justify-between gap-4 px-5 py-3">
        <Link to="/" className="flex min-w-0 items-baseline gap-2" aria-label={SITE.brand}>
          <Wordmark />
          <span className="hidden truncate text-sm font-semibold text-muted-foreground sm:inline">com Jaime</span>
        </Link>

        <nav aria-label="Menu principal" className="hidden items-center gap-1 md:flex">
          {NAV.map((item) => (
            <Link
              key={item.to}
              to={item.to}
              activeOptions={{ exact: item.to === "/" }}
              activeProps={{ className: `${linkBase} bg-primary text-primary-foreground` }}
              inactiveProps={{ className: `${linkBase} text-muted-foreground hover:text-foreground` }}
            >
              {item.label}
            </Link>
          ))}
          <a
            href={SITE.cultivaUrl}
            target="_blank"
            rel="noreferrer"
            className={`${linkBase} inline-flex items-center gap-1 text-muted-foreground hover:text-foreground`}
          >
            Cultiva <ArrowUpRight className="size-3.5" />
          </a>
        </nav>

        <div className="flex items-center gap-2">
          <Button asChild variant="ink" size="pill">
            <a href={SITE.youtubeUrl} target="_blank" rel="noreferrer">
              <Youtube /> <span>YouTube</span>
            </a>
          </Button>
          <Sheet open={open} onOpenChange={setOpen}>
            <SheetTrigger asChild>
              <Button variant="line" size="icon" className="md:hidden" aria-label="Abrir menu">
                <Menu />
              </Button>
            </SheetTrigger>
            <SheetContent side="right" className="w-72 bg-background">
              <SheetTitle className="text-left">
                <Wordmark />
              </SheetTitle>
              <nav aria-label="Menu" className="mt-8 flex flex-col gap-1">
                {NAV.map((item) => (
                  <Link
                    key={item.to}
                    to={item.to}
                    onClick={() => setOpen(false)}
                    activeOptions={{ exact: item.to === "/" }}
                    activeProps={{ className: "rounded-xl bg-primary px-4 py-3 font-display text-2xl font-extrabold text-primary-foreground" }}
                    inactiveProps={{ className: "rounded-xl px-4 py-3 font-display text-2xl font-extrabold hover:bg-muted" }}
                  >
                    {item.label}
                  </Link>
                ))}
                <a
                  href={SITE.cultivaUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="flex items-center gap-2 rounded-xl px-4 py-3 font-display text-2xl font-extrabold hover:bg-muted"
                >
                  Cultiva <ArrowUpRight className="size-5" />
                </a>
              </nav>
            </SheetContent>
          </Sheet>
        </div>
      </div>
    </header>
  );
}
