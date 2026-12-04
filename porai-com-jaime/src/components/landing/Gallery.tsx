const altino = "/fotos/edificio-altino.webp";
const mulungu = "/fotos/parque-mulungu.webp";
const centro = "/fotos/centro-sp.webp";
const borboleta = "/fotos/borboleta.webp";
const porDoSol = "/fotos/por-do-sol.webp";
const mesa = "/fotos/mesa-luz.webp";
const ibirapuera = "/fotos/ibirapuera.jpg";

const PHOTOS = [
  { src: altino, alt: "Edifício Altino Arantes visto entre prédios do centro" },
  { src: mulungu, alt: "Árvore mulungu florida em parque de São Paulo" },
  { src: centro, alt: "Vale do Anhangabaú em preto e branco" },
  { src: borboleta, alt: "Borboleta pousada em flor rosa" },
  { src: porDoSol, alt: "Pôr do sol sobre telhados da periferia" },
  { src: mesa, alt: "Mesa de madeira sob luminária" },
  { src: ibirapuera, alt: "Parque Ibirapuera em São Paulo" },
];

export function Gallery() {
  const loop = [...PHOTOS, ...PHOTOS];
  return (
    <section aria-label="Fotos de lugares" className="overflow-hidden py-16 md:py-20">
      <div className="mx-auto mb-8 max-w-6xl px-5">
        <p className="eyebrow text-muted-foreground">Direto da rua</p>
        <h2 className="mt-2 text-3xl font-extrabold md:text-4xl">Fotos de vários lugares.</h2>
      </div>
      <div className="flex w-max animate-marquee gap-4 hover:[animation-play-state:paused]">
        {loop.map((p, i) => (
          <img
            key={i}
            src={p.src}
            alt={i < PHOTOS.length ? p.alt : ""}
            aria-hidden={i >= PHOTOS.length}
            loading="lazy"
            className="h-56 w-56 shrink-0 rounded-2xl border-2 border-ink object-cover md:h-72 md:w-72"
          />
        ))}
      </div>
    </section>
  );
}
