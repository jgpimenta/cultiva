// Single source for the links and real content used across the landing page.
export const SITE = {
  brand: "Por Aí com Jaime",
  creator: "Jaime Pimenta",
  youtubeUrl: "https://www.youtube.com/@poraicomjaime",
  subscribeUrl: "https://www.youtube.com/@poraicomjaime?sub_confirmation=1",
  siteUrl: "https://jaimepimenta.com.br",
  siteLabel: "jaimepimenta.com.br",
  instagramUrl: "https://www.instagram.com/jaimepimenta.jr",
  instagramHandle: "@jaimepimenta.jr",
  cultivaUrl: "https://jaimepimenta.com.br/cultiva/login",
} as const;

// Which extra sections the page shows. The page gives travel tips, so the shop
// section stays hidden until the 3D-printed travel items are ready to sell.
// Flip `shop` to true to show it again, and edit SHOP.items before that.
export const SHOW = {
  shop: false,
} as const;

export type Video = { id: string; title: string; place: string };

export const VIDEOS: Video[] = [
  {
    id: "0v9G8YaGWgY",
    title: "Rodoviária do Tietê: o labirinto de SP",
    place: "São Paulo",
  },
  {
    id: "5-dRsqvldYI",
    title: "A passarela fechou! O que ninguém te conta sobre as Cataratas",
    place: "Foz do Iguaçu",
  },
  {
    id: "n4h-g6_l040",
    title: "Compras no Paraguai: vale a pena?",
    place: "Paraguai",
  },
];

// The 6 most-viewed videos of the channel (checked Nov 2026), shown on /videos.
// The first one opens in the player. Never show the view counts on the page.
export const FEATURED_VIDEOS: Video[] = [
  {
    id: "0v9G8YaGWgY",
    title: "Rodoviária do Tietê: o labirinto de SP",
    place: "São Paulo",
  },
  {
    id: "T-nrczNwQjI",
    title: "O que está escondido no Bom Retiro?",
    place: "São Paulo",
  },
  {
    id: "ORJRqz5R3Bs",
    title: "O guia definitivo de transporte em SP para turistas",
    place: "São Paulo",
  },
  {
    id: "ujrQEDXJKLw",
    title: "O teatro deu errado! O que fazer no Centro de SP na chuva",
    place: "Centro de SP",
  },
  {
    id: "umOHS4D1IZ0",
    title: "Mercadão de SP: vale a pena ou é cilada de turista?",
    place: "São Paulo",
  },
  {
    id: "n4h-g6_l040",
    title: "Compras no Paraguai: vale a pena?",
    place: "Paraguai",
  },
];

export const videoUrl = (id: string) => `https://youtu.be/${id}`;
export const videoThumb = (id: string) => `https://i.ytimg.com/vi/${id}/hqdefault.jpg`;
export const videoEmbed = (id: string) => `https://www.youtube-nocookie.com/embed/${id}?rel=0`;

export const PLACES = [
  "Centro de SP",
  "Ibirapuera",
  "Vila Madalena",
  "Rodoviária do Tietê",
  "Foz do Iguaçu",
  "Cataratas",
  "Paraguai",
  "Parques de SP",
  "Cafés escondidos",
];

// Placeholder text for the hidden shop section. No prices yet: set them here
// when the items are really for sale.
export const SHOP = {
  eyebrow: "Loja",
  title: "Lembranças de viagem.",
  desc: "Objetos de viagem impressos em 3D para levar um lugar com você.",
  cta: "Avisar quando abrir",
  items: [
    { name: "Luminária de ponto turístico", desc: "Silhueta de prédio ou paisagem, impressa em 3D." },
    { name: "Porta-chaves de lugar", desc: "Um lembrete pequeno do lugar que você visitou." },
    { name: "Suporte de celular", desc: "Para assistir aos vídeos durante o rolê." },
  ],
} as const;

export type ProductKind = "own" | "affiliate";
export type Product = {
  slug: string;
  name: string;
  desc: string;
  kind: ProductKind;
  marketplace: "Elo7" | "Mercado Livre" | "Amazon" | "Shopee";
  url: string;
  // Save the actual product photo in public/produtos and use /produtos/file.webp.
  image?: string;
  // Actual marketplace price in BRL; omit when it has not been confirmed.
  price?: number;
};

export function confirmedProductPrice(product: Pick<Product, "price">): number | null {
  return typeof product.price === "number" && Number.isFinite(product.price) && product.price >= 0
    ? product.price
    : null;
}

// Os 6 produtos que Jaime está exibindo no momento. Cada URL é um link de afiliado
// do próprio Jaime no Mercado Livre (meli.la), de modo que o clique é creditado a ele.
// Os três primeiros estão marcados com o tipo "own" (próprio) apenas para testar o grupo
// "Feitos por mim"; altere-os de volta para "affiliate" (afiliado) quando os produtos
// próprios reais estiverem disponíveis.
// Os preços foram obtidos nas páginas dos produtos em 04/12/2026 e sofrem alterações com frequência:
// verifique-os novamente antes de publicar qualquer preço que você mesmo não tenha confirmado.
export const PRODUCTS: Product[] = [
  {
    slug: "ssd-kingspec-240gb",
    name: "SSD KingSpec P4 240 GB SATA 2.5\"",
    desc: "Um SSD de 240 GB para trocar o HD antigo e fazer o computador ligar rápido.",
    kind: "affiliate",
    marketplace: "Mercado Livre",
    url: "https://meli.la/2XhumMp",
    image: "/produtos/ssd-kingspec-240gb.webp",
    price: 248.99,
  },
  {
    slug: "camera-dji-osmo-pocket-3",
    name: "Câmera DJI Osmo Pocket 3 Creator Combo",
    desc: "Câmera de bolso com estabilizador, para gravar vlog e viagens sem tremer.",
    kind: "own",
    marketplace: "Mercado Livre",
    url: "https://meli.la/2aAKZsD",
    image: "/produtos/camera-dji-osmo-pocket-3.webp",
    price: 4094,
  },
  {
    slug: "ssd-kingston-nv3-500gb",
    name: "SSD Kingston NV3 500 GB M.2 NVMe",
    desc: "SSD M.2 de 500 GB, mais rápido que um SSD SATA comum.",
    kind: "own",
    marketplace: "Mercado Livre",
    url: "https://meli.la/2YKYHN3",
    image: "/produtos/ssd-kingston-nv3-500gb.webp",
    price: 661.64,
  },
  {
    slug: "enclosure-ssd-m2",
    name: "Enclosure para SSD M.2 NVMe/SATA",
    desc: "Transforma um SSD M.2 em um HD externo USB.",
    kind: "affiliate",
    marketplace: "Mercado Livre",
    url: "https://meli.la/34ixA48",
    image: "/produtos/enclosure-ssd-m2.webp",
    price: 99.9,
  },
  {
    slug: "barraca-luvinco-4-pessoas",
    name: "Barraca automática Luvinco 4 pessoas",
    desc: "Barraca impermeável que monta sozinha, para camping e viagens de carro.",
    kind: "affiliate",
    marketplace: "Mercado Livre",
    url: "https://meli.la/2ADHsrt",
    image: "/produtos/barraca-luvinco-4-pessoas.webp",
    price: 429.9,
  },
  {
    slug: "lanterna-tatica-t9",
    name: "Lanterna tática T9 recarregável",
    desc: "Lanterna potente e recarregável, para acampar e para emergências.",
    kind: "affiliate",
    marketplace: "Mercado Livre",
    url: "https://meli.la/2aiisP3",
    image: "/produtos/lanterna-tatica-t9.webp",
    price: 49.78,
  },
];

export const FAQS = [
  {
    q: "Os vídeos são atualizados?",
    a: "Sempre que possível. Confira a data de cada vídeo antes de planejar a viagem.",
  },
  {
    q: "Posso sugerir um lugar?",
    a: `Pode. Deixe sua sugestão nos comentários do YouTube ou no Instagram ${SITE.instagramHandle}.`,
  },
  {
    q: "Por que assistir no YouTube?",
    a: "Lá estão os vídeos completos, com imagem, som e mais detalhes de cada lugar.",
  },
];
