import { createFileRoute } from "@tanstack/react-router";
import {
  ArrowUpRight,
  ShoppingBag,
} from "lucide-react";

import { PageIntro } from "@/components/site/PageIntro";
import { Button } from "@/components/ui/button";
import { PRODUCTS, confirmedProductPrice, type Product } from "@/lib/site";

const TITLE = "Loja de viagem — Por Aí com Jaime";
const DESCRIPTION = "Indicações de produtos para viagem, com compra e entrega pelo marketplace.";

const currency = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

export const Route = createFileRoute("/loja")({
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
  component: LojaPage,
});

function ProductCard({ product }: { product: Product }) {
  const price = confirmedProductPrice(product);
  const affiliate = product.kind === "affiliate";
  const preposition = product.marketplace === "Amazon" || product.marketplace === "Shopee" ? "na" : "no";

  return (
    <li className="flex h-full flex-col overflow-hidden rounded-2xl border-2 border-ink bg-card shadow-pop transition-transform hover:-translate-y-1">
      <div className="relative grid aspect-[4/3] place-items-center overflow-hidden border-b-2 border-ink bg-secondary">
        {product.image ? (
          <img src={product.image} alt={product.name} loading="lazy" className="h-full w-full object-contain" />
        ) : (
          <p className="text-sm text-muted-foreground">Foto em breve</p>
        )}
        <span className="absolute left-4 top-4 rounded-full border-2 border-ink bg-card px-3 py-1 text-xs font-bold">
          {affiliate ? "Indicação de afiliado" : "Criação do Jaime"}
        </span>
      </div>
      <div className="flex flex-1 flex-col p-5">
        <p className="eyebrow text-muted-foreground">{product.marketplace}</p>
        <h3 className="mt-2 text-2xl font-extrabold leading-tight">{product.name}</h3>
        <p className="mt-3 flex-1 text-muted-foreground">{product.desc}</p>
        <p className={price === null ? "mt-4 text-sm text-muted-foreground" : "mt-4 text-2xl font-extrabold"}>
          {price === null ? "Consulte o preço no marketplace" : currency.format(price)}
        </p>
        <Button asChild variant={affiliate ? "line" : "sun"} size="pill" className="mt-6 w-full justify-between">
          <a
            href={product.url}
            target="_blank"
            rel={affiliate ? "noopener noreferrer sponsored" : "noopener noreferrer"}
            aria-label={`Ver ${product.name} ${preposition} ${product.marketplace} (abre em nova aba)`}
          >
            Ver {preposition} {product.marketplace} <ArrowUpRight />
          </a>
        </Button>
      </div>
    </li>
  );
}

function ProductGroup({ kind }: { kind: Product["kind"] }) {
  const own = kind === "own";
  const products = PRODUCTS.filter((product) => product.kind === kind);
  if (products.length === 0) return null;

  return (
    <section aria-labelledby={`produtos-${kind}`} className="mt-12">
      <div className="flex items-end justify-between gap-4 border-b-2 border-ink pb-4">
        <div>
          <p className="eyebrow text-muted-foreground">{own ? "Impressão 3D" : "Curadoria de viagem"}</p>
          <h2 id={`produtos-${kind}`} className="mt-2 text-3xl font-extrabold md:text-4xl">
            {own ? "Feitos por mim." : "Indicações para viajar."}
          </h2>
        </div>
        <span className="hidden text-sm font-semibold text-muted-foreground sm:block">
          {products.length} {products.length === 1 ? "item" : "itens"}
        </span>
      </div>
      <ul className="mt-6 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
        {products.map((product) => <ProductCard key={product.slug} product={product} />)}
      </ul>
    </section>
  );
}

export function LojaPage() {
  return (
    <main>
      <PageIntro eyebrow="Loja" title={<>Coisas boas para levar <span className="highlight">por aí.</span></>}>
        Produtos úteis para viagem, escolhidos a dedo. A compra e a entrega são feitas pelo marketplace.
      </PageIntro>

      <div className="mx-auto max-w-6xl px-5 pb-20">
        <ProductGroup kind="own" />
        <ProductGroup kind="affiliate" />

        <aside className="mt-14 flex flex-col gap-4 rounded-2xl border-2 border-ink bg-ink p-6 text-ink-foreground sm:flex-row sm:items-start">
          <ShoppingBag className="size-7 shrink-0 text-primary" aria-hidden="true" />
          <div>
            <h2 className="text-xl font-bold">Compra transparente.</h2>
            <p className="mt-2 max-w-3xl text-ink-foreground/75">
              Os botões levam ao site parceiro. Nas indicações de afiliado, eu posso receber uma comissão do marketplace quando uma compra é feita pelo link.
            </p>
            <p className="mt-2 max-w-3xl text-sm text-ink-foreground/75">
              Preços podem mudar. O valor e a disponibilidade finais são os informados pelo marketplace.
            </p>
          </div>
        </aside>
      </div>
    </main>
  );
}
