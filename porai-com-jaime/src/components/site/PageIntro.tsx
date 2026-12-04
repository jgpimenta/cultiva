import type { ReactNode } from "react";

export function PageIntro({ eyebrow, title, children }: { eyebrow: string; title: ReactNode; children?: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl px-5 pb-10 pt-14 md:pb-14 md:pt-20">
      <p className="eyebrow text-muted-foreground">{eyebrow}</p>
      <h1 className="mt-3 max-w-3xl text-5xl font-extrabold leading-[0.95] md:text-7xl">{title}</h1>
      {children && <div className="mt-5 max-w-xl text-lg text-muted-foreground">{children}</div>}
    </div>
  );
}
