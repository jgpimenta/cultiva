const STEPS = [
  { n: "1", title: "Escolha um lugar", text: "Navegue pelos destinos no site ou no canal." },
  { n: "2", title: "Assista ao vídeo", text: "Veja como é o lugar antes de sair de casa." },
  { n: "3", title: "Planeje e vá", text: "Use as dicas para montar seu roteiro. E vai por aí." },
];

export function HowItWorks() {
  return (
    <section className="border-y-2 border-ink bg-primary text-primary-foreground">
      <div className="mx-auto max-w-6xl px-5 py-20 md:py-24">
        <p className="eyebrow">Como funciona</p>
        <h2 className="mt-3 text-4xl font-extrabold leading-[1] md:text-6xl">Três passos. Só.</h2>
        <ol className="mt-12 grid gap-5 md:grid-cols-3">
          {STEPS.map((s) => (
            <li key={s.n} className="rounded-2xl border-2 border-ink bg-card p-6 text-card-foreground shadow-pop">
              <span className="font-display text-6xl font-extrabold leading-none">{s.n}</span>
              <h3 className="mt-4 text-2xl font-bold">{s.title}</h3>
              <p className="mt-2 text-muted-foreground">{s.text}</p>
            </li>
          ))}
        </ol>
      </div>
    </section>
  );
}
