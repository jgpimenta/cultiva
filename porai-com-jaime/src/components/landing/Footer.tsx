import { Link } from "@tanstack/react-router";
import { SITE } from "@/lib/site";
import { Wordmark } from "./Wordmark";

export function Footer() {
  return (
    <footer className="border-t border-border">
      <div className="mx-auto flex max-w-6xl flex-col gap-5 px-5 py-8 text-sm text-muted-foreground md:flex-row md:items-center md:justify-between">
        <div className="flex items-baseline gap-2">
          <Wordmark className="text-xl" />
          <span>© 2026 {SITE.brand.replace("Jaime", SITE.creator)}</span>
        </div>
        <nav aria-label="Rodapé" className="flex flex-wrap gap-x-5 gap-y-2 font-semibold">
          <Link to="/fotos" className="hover:text-foreground">Fotos</Link>
          <Link to="/blog" className="hover:text-foreground">Blog</Link>
          <Link to="/videos" className="hover:text-foreground">Vídeos</Link>
          <Link to="/loja" className="hover:text-foreground">Loja</Link>
          <a href={SITE.cultivaUrl} target="_blank" rel="noreferrer" className="hover:text-foreground">Cultiva</a>
          <a href={SITE.youtubeUrl} target="_blank" rel="noreferrer" className="hover:text-foreground">YouTube</a>
          <a href={SITE.instagramUrl} target="_blank" rel="noreferrer" className="hover:text-foreground">Instagram</a>
        </nav>
      </div>
    </footer>
  );
}
