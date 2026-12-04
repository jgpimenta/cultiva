<!-- LOVABLE:BEGIN -->
> [!IMPORTANT]
> This project is connected to [Lovable](https://lovable.dev). Avoid rewriting
> published git history — force pushing, or rebasing/amending/squashing commits
> that are already pushed — as it rewrites history on Lovable's side and the
> user will likely lose their project history.
>
> Commits you push to the connected branch sync back to Lovable and show up in
> the editor, so keep the branch in a working state.

## What Lovable manages

Rules outside this block are the project's own. Change the pieces below in
Lovable, not by hand. With the [Lovable MCP](https://mcp.lovable.dev)
connected, `send_message` asks Lovable to do it; otherwise ask the user to
use the editor.

- **Database.** Do not add or edit `supabase/migrations/` or `drizzle/`.
  Ask Lovable to change the schema.
- **Generated files.** Do not edit a file whose header says it is automatically
  generated.
- **AI gateway.** Keep model calls on Lovable's gateway, and keep
  `LOVABLE_API_KEY` out of browser code.
- **Connectors.** Lovable provides native connectors. `list_connectors` shows
  which are enabled; `add_connector` only returns the dashboard link. When a
  connector is enabled, calls go through the connector gateway and need
  `LOVABLE_API_KEY`. When Lovable does not provide one, users can bring their
  own key and store it in Secrets.
- **Secrets.** Lovable manages them. Do not put secret values in the repo.
<!-- LOVABLE:END -->

## Project rules

- Landing page sections live in `src/components/landing/`, composed by `src/routes/index.tsx`; keeps each section small and editable.
- Links, video lists, places and FAQ live in `src/lib/site.ts`, photos in `src/lib/photos.ts`, blog posts in `src/lib/blog.ts`; one place per kind of real content.
- Header and footer are rendered once in `src/routes/__root.tsx` around `<Outlet />`; each page (`/`, `/fotos`, `/blog`, `/blog/$slug`, `/videos`) renders only its `<main>`. External apps (Cultiva) are plain links in the menu, not routes.
- Photos are plain WebP files in `public/fotos/` (≤1400px), referenced by path (`/fotos/...`) from `src/lib/photos.ts`, `src/lib/blog.ts` and the landing components; keeps the exported code self-contained.
- The app must stay deployable outside Lovable: no Lovable-only runtime (asset storage, backend) in app code. Public files and relative paths only, and `DEPLOY.md` keeps the self-host commands current.
- Optional landing sections are gated by the `SHOW` flags in `src/lib/site.ts`; keep a section's component in `src/components/landing/` and toggle the flag instead of deleting it, so a section can be hidden and re-shown on demand.
