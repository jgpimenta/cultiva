import { Check } from "lucide-react";
const centro = "/fotos/role-centro.webp";
const metro = "/fotos/metro-vila-madalena.webp";
const cafe = "/fotos/cafe-concerto.webp";
import { cn } from "@/lib/utils";

const ROWS = [
  {
    tag: "Sem filtro",
    title: "Como é o lugar, na prática.",
    points: ["A rua, o movimento e o clima de verdade.", "O que vale a pena e o que evitar."],
    img: centro,
    alt: "Vista do Largo do Paissandu, centro de São Paulo",
    caption: "Rolê pelo centro de SP",
  },
  {
    tag: "Sem perrengue",
    title: "Horário, preço e como chegar.",
    points: ["Qual metrô, ônibus ou estrada pegar.", "Quanto gastar e quando ir."],
    img: metro,
    alt: "Trem chegando na estação Vila Madalena do metrô",
    caption: "Estação Vila Madalena",
  },
  {
    tag: "Sem roteiro pronto",
    title: "Histórias de quem já foi.",
    points: ["Curiosidades e cantos escondidos.", "O lado que ninguém te conta."],
    img: cafe,
    alt: "Pessoas caminhando até o Café Concerto",
    caption: "Café Concerto",
  },
];

export function Solution() {
  return (
    <section className="mx-auto max-w-6xl px-5 py-20 md:py-28">
      <p className="eyebrow text-muted-foreground">A solução</p>
      <h2 className="mt-3 text-4xl font-extrabold leading-[1] md:text-6xl">
        Cada lugar, <span className="highlight">um vídeo.</span>
      </h2>
      <p className="mt-4 max-w-lg text-lg text-muted-foreground">
        Você assiste em poucos minutos e já sabe como é o lugar.
      </p>

      <div className="mt-14 space-y-16 md:space-y-24">
        {ROWS.map((r, i) => (
          <article key={r.title} className="grid items-center gap-8 md:grid-cols-2 md:gap-14">
            <figure
              className={cn(
                "relative overflow-hidden rounded-3xl border-2 border-ink shadow-pop photo-fade",
                i % 2 === 1 && "md:order-2",
              )}
            >
              <img src={r.img} alt={r.alt} className="aspect-[4/3] w-full object-cover" loading="lazy" />
              <figcaption className="absolute bottom-4 left-4 z-10 text-sm font-bold text-ink-foreground">
                📍 {r.caption}
              </figcaption>
            </figure>
            <div>
              <span className="eyebrow rounded-full bg-primary px-3 py-1 text-primary-foreground">{r.tag}</span>
              <h3 className="mt-5 text-3xl font-extrabold leading-tight md:text-4xl">{r.title}</h3>
              <ul className="mt-5 space-y-3">
                {r.points.map((p) => (
                  <li key={p} className="flex gap-3 text-lg">
                    <span className="mt-1 grid size-6 shrink-0 place-items-center rounded-full bg-ink text-ink-foreground">
                      <Check className="size-3.5" strokeWidth={3} />
                    </span>
                    {p}
                  </li>
                ))}
              </ul>
            </div>
          </article>
        ))}
      </div>
    </section>
  );
}
