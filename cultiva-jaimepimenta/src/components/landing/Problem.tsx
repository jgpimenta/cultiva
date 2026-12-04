import { Link } from "@tanstack/react-router";
import { X } from "lucide-react";

const PAINS = [
  {
    title: "Listas que todo mundo copia.",
    text: "\"10 coisas para fazer\" que repetem os mesmos lugares de sempre.",
  },
  {
    title: "Foto bonita, zero informação.",
    text: "Ninguém diz como chegar, quanto custa ou qual o melhor horário.",
  },
  {
    title: "Só descobre depois de ir.",
    text: "E aí já gastou tempo e dinheiro num lugar que não valia.",
  },
];

export function Problem() {
  return (
    <section className="bg-ink text-ink-foreground">
      <div className="mx-auto max-w-6xl px-5 py-20 md:py-28">
        <p className="eyebrow text-primary">O problema</p>
        <h2 className="mt-3 max-w-2xl text-4xl font-extrabold leading-[1] md:text-6xl">
          Planejar um passeio cansa.
        </h2>
        <ul className="mt-12 grid gap-4 md:grid-cols-3">
          {PAINS.map((p) => (
            <li key={p.title} className="rounded-2xl border border-ink-border bg-ink-foreground/[0.04] p-6">
              <span className="grid size-9 place-items-center rounded-full bg-signal text-signal-foreground">
                <X className="size-4" strokeWidth={3} />
              </span>
              <h3 className="mt-5 text-xl font-bold">{p.title}</h3>
              <p className="mt-2 leading-relaxed text-ink-muted">{p.text}</p>
            </li>
          ))}
        </ul>
        <p className="mt-12 max-w-xl font-display text-2xl font-bold leading-snug md:text-3xl">
          Às vezes, pra viver uma aventura, não precisa ir longe.{" "}
          <span className="text-primary">Só precisa saber onde ir.</span>
        </p>
        <p className="mt-5 max-w-lg leading-relaxed text-ink-muted">
          E nem tudo precisa de vídeo: as dicas curtas, pra consultar rápido antes de sair, ficam no{" "}
          <Link to="/blog" className="font-bold text-primary underline-offset-4 hover:underline">
            blog
          </Link>
          .
        </p>
      </div>
    </section>
  );
}
