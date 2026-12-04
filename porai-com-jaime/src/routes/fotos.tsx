import { useEffect, useMemo, useState } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { ChevronLeft, ChevronRight, MapPin } from "lucide-react";
import { Dialog, DialogContent, DialogTitle } from "@/components/ui/dialog";
import { PageIntro } from "@/components/site/PageIntro";
import { ALL, PHOTOS, citiesOf, filterPhotos, formatPhotoDate, themesOf } from "@/lib/photos";
import { cn } from "@/lib/utils";

const TITLE = "Fotos — Por Aí com Jaime";
const DESCRIPTION = "Fotos que o Jaime tira por aí: ruas, prédios, parques e detalhes de cada cidade.";

export const Route = createFileRoute("/fotos")({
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
  component: FotosPage,
});

function Chip({ active, onClick, children }: { active: boolean; onClick: () => void; children: string }) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      className={cn(
        "rounded-full border-2 border-ink px-4 py-2 text-sm font-bold transition-all",
        active ? "bg-ink text-ink-foreground" : "bg-card hover:-translate-y-0.5 hover:shadow-pop-sm",
      )}
    >
      {children}
    </button>
  );
}

function FotosPage() {
  const [city, setCity] = useState(ALL);
  const [theme, setTheme] = useState(ALL);
  const [openIndex, setOpenIndex] = useState<number | null>(null);

  const cities = citiesOf(PHOTOS);
  const themes = themesOf(filterPhotos(PHOTOS, city, ALL));
  const shown = useMemo(() => filterPhotos(PHOTOS, city, theme), [city, theme]);
  const current = openIndex === null ? undefined : shown[openIndex];

  const step = (dir: number) =>
    setOpenIndex((i) => (i === null ? i : (i + dir + shown.length) % shown.length));

  useEffect(() => {
    if (openIndex === null) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "ArrowRight") step(1);
      if (e.key === "ArrowLeft") step(-1);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  });

  return (
    <main>
      <PageIntro eyebrow="Fotos" title={<>O que eu vejo <span className="highlight">por aí.</span></>}>
        Fotos que eu tiro nos lugares que visito. Escolha a cidade e o tema.
      </PageIntro>

      <div className="mx-auto max-w-6xl px-5">
        <div className="space-y-4 border-y-2 border-ink py-5">
          {cities.length > 1 && (
            <div className="flex flex-wrap items-center gap-2">
              <span className="eyebrow mr-2 w-16 text-muted-foreground">Cidade</span>
              {[ALL, ...cities].map((c) => (
                <Chip key={c} active={city === c} onClick={() => { setCity(c); setTheme(ALL); }}>
                  {c}
                </Chip>
              ))}
            </div>
          )}
          <div className="flex flex-wrap items-center gap-2">
            <span className="eyebrow mr-2 w-16 text-muted-foreground">Tema</span>
            {[ALL, ...themes].map((t) => (
              <Chip key={t} active={theme === t} onClick={() => setTheme(t)}>
                {t}
              </Chip>
            ))}
          </div>
        </div>
        <p className="mt-4 text-sm font-semibold text-muted-foreground">
          {shown.length} {shown.length === 1 ? "foto" : "fotos"}
          {cities.length === 1 && ` em ${cities[0]}`}
        </p>

        <ul className="mt-6 columns-2 gap-4 pb-20 md:columns-3 md:gap-5">
          {shown.map((p, i) => (
            <li key={p.src} className="mb-4 break-inside-avoid md:mb-5">
              <button
                type="button"
                onClick={() => setOpenIndex(i)}
                className="group relative block w-full overflow-hidden rounded-2xl border-2 border-ink bg-ink text-left shadow-pop transition-transform hover:-translate-y-1"
              >
                <img src={p.src} alt={p.alt} loading="lazy" className="w-full transition-transform duration-500 group-hover:scale-105" />
                <span className="photo-fade absolute inset-0" />
                <span className="absolute inset-x-0 bottom-0 z-10 p-3 text-ink-foreground md:p-4">
                  <span className="block text-sm font-bold leading-tight md:text-base">{p.place}</span>
                  <span className="mt-0.5 block text-xs text-ink-foreground/75">
                    {p.theme}
                    {p.date && ` · ${formatPhotoDate(p.date)}`}
                  </span>
                </span>
              </button>
            </li>
          ))}
        </ul>
      </div>

      <Dialog open={current !== undefined} onOpenChange={(o) => !o && setOpenIndex(null)}>
        <DialogContent className="max-w-5xl gap-0 overflow-hidden border-2 border-ink bg-ink p-0 text-ink-foreground">
          {current && (
            <>
              <div className="relative bg-ink">
                <img src={current.src} alt={current.alt} className="mx-auto max-h-[75vh] w-auto object-contain" />
                {shown.length > 1 && (
                  <>
                    <button type="button" aria-label="Foto anterior" onClick={() => step(-1)} className="absolute left-3 top-1/2 grid size-11 -translate-y-1/2 place-items-center rounded-full bg-primary text-primary-foreground shadow-soft">
                      <ChevronLeft />
                    </button>
                    <button type="button" aria-label="Próxima foto" onClick={() => step(1)} className="absolute right-3 top-1/2 grid size-11 -translate-y-1/2 place-items-center rounded-full bg-primary text-primary-foreground shadow-soft">
                      <ChevronRight />
                    </button>
                  </>
                )}
              </div>
              <div className="flex items-center justify-between gap-4 p-4">
                <div>
                  <DialogTitle className="text-lg font-bold">{current.place}</DialogTitle>
                  <p className="mt-0.5 flex items-center gap-1 text-sm text-ink-foreground/70">
                    <MapPin className="size-3.5" /> {current.city} · {current.theme}
                    {current.date && ` · ${formatPhotoDate(current.date)}`}
                  </p>
                </div>
                <span className="text-sm text-ink-foreground/60">
                  {(openIndex ?? 0) + 1}/{shown.length}
                </span>
              </div>
            </>
          )}
        </DialogContent>
      </Dialog>
    </main>
  );
}
