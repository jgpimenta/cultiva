import { Link, createFileRoute, notFound } from "@tanstack/react-router";
import { ArrowLeft, Check, Youtube } from "lucide-react";
import { Button } from "@/components/ui/button";
import { formatPostDate, getPost, readingMinutes } from "@/lib/blog";
import { SITE, videoEmbed } from "@/lib/site";

export const Route = createFileRoute("/blog/$slug")({
  loader: ({ params }) => {
    const post = getPost(params.slug);
    if (!post) throw notFound();
    return { post };
  },
  head: ({ loaderData }) => {
    const title = loaderData ? `${loaderData.post.title} — Por Aí com Jaime` : "Artigo não encontrado — Por Aí com Jaime";
    const description = loaderData?.post.excerpt ?? "Este artigo não existe ou mudou de endereço.";
    return {
      meta: [
        { title },
        { name: "description", content: description },
        { property: "og:title", content: title },
        { property: "og:description", content: description },
        { property: "og:type", content: "article" },
        { name: "twitter:card", content: "summary_large_image" },
        ...(loaderData ? [] : [{ name: "robots", content: "noindex" }]),
      ],
    };
  },
  notFoundComponent: PostNotFound,
  component: PostPage,
});

function PostNotFound() {
  return (
    <main className="mx-auto max-w-2xl px-5 py-24 text-center">
      <h1 className="text-4xl font-extrabold">Artigo não encontrado.</h1>
      <p className="mt-3 text-muted-foreground">Ele pode ter mudado de endereço.</p>
      <Button asChild variant="ink" size="pill" className="mt-8">
        <Link to="/blog">Ver todos os artigos</Link>
      </Button>
    </main>
  );
}

function PostPage() {
  const { post } = Route.useLoaderData();

  return (
    <main>
      <article className="mx-auto max-w-3xl px-5 pb-20 pt-10 md:pt-14">
        <Link to="/blog" className="inline-flex items-center gap-1.5 text-sm font-bold text-muted-foreground hover:text-foreground">
          <ArrowLeft className="size-4" /> Blog
        </Link>
        <p className="eyebrow mt-8 text-muted-foreground">
          {post.tag} · {formatPostDate(post.date)} · {readingMinutes(post)} min de leitura
        </p>
        <h1 className="mt-3 text-4xl font-extrabold leading-[1.02] md:text-6xl">{post.title}</h1>
        <p className="mt-4 text-xl text-muted-foreground">{post.excerpt}</p>

        <div className="mt-8 overflow-hidden rounded-3xl border-2 border-ink shadow-pop">
          <img src={post.cover} alt={post.coverAlt} className="aspect-[16/9] w-full object-cover" />
        </div>

        <div className="mt-10 space-y-8 text-lg leading-relaxed">
          {post.sections.map((s, i) => (
            <section key={i}>
              {s.heading && <h2 className="mb-3 text-2xl font-extrabold md:text-3xl">{s.heading}</h2>}
              {s.paragraphs?.map((p) => (
                <p key={p} className="mb-4 text-foreground/85">{p}</p>
              ))}
              {s.tips && (
                <ul className="space-y-3 rounded-2xl border-2 border-ink bg-secondary p-5">
                  {s.tips.map((t) => (
                    <li key={t} className="flex gap-3">
                      <span className="mt-1 grid size-6 shrink-0 place-items-center rounded-full bg-primary text-primary-foreground">
                        <Check className="size-4" />
                      </span>
                      <span>{t}</span>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          ))}
        </div>

        {post.videoId && (
          <section className="mt-14">
            <p className="eyebrow text-muted-foreground">Veja no vídeo</p>
            <div className="mt-3 aspect-video overflow-hidden rounded-3xl border-2 border-ink bg-ink shadow-pop">
              <iframe
                src={videoEmbed(post.videoId)}
                title={post.title}
                loading="lazy"
                allow="accelerometer; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
                allowFullScreen
                className="h-full w-full"
              />
            </div>
            <Button asChild variant="ink" size="pill" className="mt-6">
              <a href={SITE.subscribeUrl} target="_blank" rel="noreferrer">
                <Youtube /> Inscrever-se no canal
              </a>
            </Button>
          </section>
        )}
      </article>
    </main>
  );
}
