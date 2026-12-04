import { Link, createFileRoute } from "@tanstack/react-router";
import { ArrowRight } from "lucide-react";
import { PageIntro } from "@/components/site/PageIntro";
import { POSTS, formatPostDate, readingMinutes } from "@/lib/blog";

const TITLE = "Blog — Por Aí com Jaime";
const DESCRIPTION = "Artigos e dicas de viagem do Jaime: roteiros, transporte e lugares para conhecer.";

export const Route = createFileRoute("/blog/")({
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
  component: BlogPage,
});

function BlogPage() {
  const posts = [...POSTS].sort((a, b) => b.date.localeCompare(a.date));
  const [first, ...rest] = posts;

  return (
    <main>
      <PageIntro eyebrow="Blog" title={<>Dicas para a <span className="highlight">próxima viagem.</span></>}>
        Roteiros, transporte e o que vale a pena em cada lugar. Curto e direto.
      </PageIntro>

      <div className="mx-auto max-w-6xl px-5 pb-20">
        {first && (
          <Link
            to="/blog/$slug"
            params={{ slug: first.slug }}
            className="group grid overflow-hidden rounded-3xl border-2 border-ink bg-card shadow-pop transition-transform hover:-translate-y-1 md:grid-cols-2"
          >
            <div className="aspect-[4/3] overflow-hidden bg-ink md:aspect-auto">
              <img src={first.cover} alt={first.coverAlt} className="h-full w-full object-cover transition-transform duration-500 group-hover:scale-105" />
            </div>
            <div className="flex flex-col justify-center p-6 md:p-10">
              <p className="eyebrow text-muted-foreground">
                {first.tag} · {formatPostDate(first.date)}
              </p>
              <h2 className="mt-3 text-3xl font-extrabold leading-tight md:text-4xl">{first.title}</h2>
              <p className="mt-3 text-muted-foreground">{first.excerpt}</p>
              <span className="mt-6 inline-flex items-center gap-2 font-bold">
                Ler artigo · {readingMinutes(first)} min <ArrowRight className="size-4 transition-transform group-hover:translate-x-1" />
              </span>
            </div>
          </Link>
        )}

        {rest.length > 0 && (
          <ul className="mt-8 grid gap-6 md:grid-cols-2 lg:grid-cols-3">
            {rest.map((p) => (
              <li key={p.slug}>
                <Link
                  to="/blog/$slug"
                  params={{ slug: p.slug }}
                  className="group block h-full overflow-hidden rounded-2xl border-2 border-ink bg-card shadow-pop transition-transform hover:-translate-y-1"
                >
                  <div className="aspect-[16/10] overflow-hidden bg-ink">
                    <img src={p.cover} alt={p.coverAlt} loading="lazy" className="h-full w-full object-cover transition-transform duration-500 group-hover:scale-105" />
                  </div>
                  <div className="p-5">
                    <p className="eyebrow text-muted-foreground">
                      {p.tag} · {readingMinutes(p)} min
                    </p>
                    <h3 className="mt-2 text-xl font-bold leading-snug">{p.title}</h3>
                    <p className="mt-2 text-sm text-muted-foreground">{p.excerpt}</p>
                  </div>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </div>
    </main>
  );
}
