import { cn } from "@/lib/utils";

export function Wordmark({ className, light = false }: { className?: string; light?: boolean }) {
  return (
    <span
      className={cn(
        "font-display text-2xl font-extrabold lowercase leading-none tracking-tighter",
        light ? "text-ink-foreground" : "text-foreground",
        className,
      )}
    >
      por <span className="text-primary [-webkit-text-stroke:1px_var(--ink)]">aí</span>
    </span>
  );
}
