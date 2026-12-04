// Blog articles for /blog. The two posts below are starter examples based on
// the channel's videos: replace or remove them when real articles are ready.
const ibira = "/fotos/parque-mulungu.webp";
const metro = "/fotos/metro-vila-madalena.webp";

export type PostSection = { heading?: string; paragraphs?: string[]; tips?: string[] };

export type Post = {
  slug: string;
  title: string;
  excerpt: string;
  date: string; // YYYY-MM-DD
  tag: string;
  cover: string;
  coverAlt: string;
  videoId?: string;
  sections: PostSection[];
};

export const POSTS: Post[] = [
  {
    slug: "ibirapuera-meio-dia",
    title: "Ibirapuera sem pressa: um roteiro de meio dia",
    excerpt: "Por onde entrar, o que ver primeiro e como aproveitar o parque sem cansar.",
    date: "2026-11-22",
    tag: "São Paulo",
    cover: ibira,
    coverAlt: "Árvore florida em parque de São Paulo",
    videoId: "aIPBi-uw0WA",
    sections: [
      {
        paragraphs: [
          "O Ibirapuera é grande. Dá para passar o dia todo lá. Mas meio dia já mostra o melhor do parque, se você tiver um plano simples.",
        ],
      },
      {
        heading: "Antes de ir",
        tips: [
          "Chegue cedo. A luz é melhor e o parque está mais vazio.",
          "Leve água e protetor solar. Tem muita área aberta.",
          "Use tênis confortável. Você vai andar bastante.",
        ],
      },
      {
        heading: "O que ver",
        paragraphs: [
          "Comece pelo lago e siga até a marquise. Perto dela ficam a Oca, o MAM e o Museu Afro Brasil. Escolha um museu só, para não correr.",
          "Se sobrar tempo, passe pelo Pavilhão Japonês e pelo Planetário.",
        ],
      },
      {
        heading: "Dica final",
        paragraphs: ["Confira os horários dos museus antes de sair de casa. Eles mudam em feriados."],
      },
    ],
  },
  {
    slug: "metro-de-sp-para-turistas",
    title: "Metrô de SP para quem está chegando agora",
    excerpt: "Como pagar, quando evitar e como não se perder nas baldeações.",
    date: "2026-11-15",
    tag: "Transporte",
    cover: metro,
    coverAlt: "Trem do metrô passando na estação Vila Madalena",
    videoId: "ORJRqz5R3Bs",
    sections: [
      {
        paragraphs: [
          "O metrô é o jeito mais fácil de conhecer São Paulo. É rápido, chega perto dos principais pontos e foge do trânsito.",
        ],
      },
      {
        heading: "Como pagar",
        tips: [
          "Muitas catracas aceitam cartão por aproximação.",
          "Se for ficar vários dias, vale fazer o Bilhete Único.",
          "Confira o preço atual da passagem no site do Metrô.",
        ],
      },
      {
        heading: "Quando evitar",
        paragraphs: [
          "Evite o começo da manhã e o fim da tarde em dias de semana. Os vagões ficam lotados.",
        ],
      },
      {
        heading: "Para não se perder",
        tips: [
          "Cada linha tem uma cor. Siga a cor nas placas.",
          "Olhe o nome da última estação: ele mostra o sentido do trem.",
          "Baixe o mapa no celular antes de sair.",
        ],
      },
    ],
  },
];

export const getPost = (slug: string) => POSTS.find((p) => p.slug === slug);

export function formatPostDate(date: string): string {
  return new Date(`${date}T12:00:00Z`).toLocaleDateString("pt-BR", {
    day: "numeric",
    month: "long",
    year: "numeric",
    timeZone: "UTC",
  });
}

export function readingMinutes(post: Post): number {
  const words = post.sections
    .flatMap((s) => [s.heading ?? "", ...(s.paragraphs ?? []), ...(s.tips ?? [])])
    .join(" ")
    .split(/\s+/).length;
  return Math.max(1, Math.round(words / 200));
}
