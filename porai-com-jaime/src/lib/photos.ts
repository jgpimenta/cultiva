// Photo gallery content for /fotos. Add a photo: put the file in public/fotos
// and add one entry here. `date` is optional ("2026-05").
const altino = "/fotos/edificio-altino.webp";
const mulungu = "/fotos/parque-mulungu.webp";
const centro = "/fotos/centro-sp.webp";
const borboleta = "/fotos/borboleta.webp";
const porDoSol = "/fotos/por-do-sol.webp";
const mesa = "/fotos/mesa-luz.webp";
const metro = "/fotos/metro-vila-madalena.webp";
const paissandu = "/fotos/role-centro.webp";
const cafe = "/fotos/cafe-concerto.webp";

export const THEMES = ["Centro", "Prédios", "Parques e natureza", "Transporte", "Bairros", "Detalhes"] as const;
export type Theme = (typeof THEMES)[number];

export type Photo = {
  src: string;
  alt: string;
  city: string;
  place: string;
  theme: Theme;
  date?: string;
};

export const PHOTOS: Photo[] = [
  { src: paissandu, alt: "Largo do Paissandu com igreja e palmeiras", city: "São Paulo", place: "Largo do Paissandu", theme: "Centro" },
  { src: altino, alt: "Edifício Altino Arantes visto de baixo contra o céu azul", city: "São Paulo", place: "Edifício Altino Arantes", theme: "Prédios" },
  { src: mulungu, alt: "Árvore mulungu com flores vermelhas em parque", city: "São Paulo", place: "Parque", theme: "Parques e natureza" },
  { src: metro, alt: "Trem do metrô passando rápido na estação", city: "São Paulo", place: "Estação Vila Madalena", theme: "Transporte" },
  { src: centro, alt: "Prédios e árvores do centro em preto e branco", city: "São Paulo", place: "Centro de SP", theme: "Centro" },
  { src: porDoSol, alt: "Pôr do sol sobre os telhados de um bairro", city: "São Paulo", place: "Pôr do sol no bairro", theme: "Bairros" },
  { src: cafe, alt: "Pessoas caminhando até o prédio do Café Concerto, em preto e branco", city: "São Paulo", place: "Café Concerto", theme: "Centro" },
  { src: borboleta, alt: "Borboleta preta e amarela pousada em flor rosa", city: "São Paulo", place: "Jardim", theme: "Parques e natureza" },
  { src: mesa, alt: "Mesa de madeira e cadeiras sob uma luminária", city: "São Paulo", place: "Galeria", theme: "Detalhes" },
];

export const ALL = "Todas";

export function filterPhotos(photos: Photo[], city: string, theme: string): Photo[] {
  return photos.filter(
    (p) => (city === ALL || p.city === city) && (theme === ALL || p.theme === theme),
  );
}

export function citiesOf(photos: Photo[]): string[] {
  return [...new Set(photos.map((p) => p.city))];
}

export function themesOf(photos: Photo[]): Theme[] {
  return THEMES.filter((t) => photos.some((p) => p.theme === t));
}

export function formatPhotoDate(date: string): string {
  const [y, m] = date.split("-");
  const months = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];
  const month = m ? months[Number(m) - 1] : undefined;
  return month ? `${month} ${y}` : (y ?? date);
}
