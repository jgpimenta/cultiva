import { ShoppingBag } from "lucide-react";
import { Button } from "@/components/ui/button";
import { SHOP, SITE } from "@/lib/site";

// Hidden by default: SHOW.shop in src/lib/site.ts is false.
// Turn it on when the 3D-printed travel items are ready to sell, and edit
// SHOP.items (names, descriptions, prices) in src/lib/site.ts before that.
export function Shop() {
  return (
    <section id="loja" className="mx-auto max-w-6xl scroll-mt-20 px-5 py-20 md:py-28">
      <p className="eyebrow text-muted-foreground">{SHOP.eyebrow}</p>
      <h2 className="mt-3 text-4xl font-extrabold leading-[1] md:text-6xl">{SHOP.title}</h2>
      <p className="mt-4 max-w-lg text-lg text-muted-foreground">{SHOP.desc}</p>

      <ul className="mt-12 grid gap-5 md:grid-cols-3">
        {SHOP.items.map((item) => (
          <li key={item.name} className="flex flex-col rounded-2xl border-2 border-ink bg-card p-6 shadow-pop">
            <h3 className="text-xl font-bold">{item.name}</h3>
            <p className="mt-2 text-muted-foreground">{item.desc}</p>
          </li>
        ))}
      </ul>

      <Button asChild variant="sun" size="pill" className="mt-8">
        <a href={SITE.instagramUrl} target="_blank" rel="noreferrer">
          <ShoppingBag /> {SHOP.cta}
        </a>
      </Button>
    </section>
  );
}
