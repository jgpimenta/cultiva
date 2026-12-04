import { Accordion, AccordionContent, AccordionItem, AccordionTrigger } from "@/components/ui/accordion";
import { FAQS } from "@/lib/site";

export function Faq() {
  return (
    <section id="faq" className="mx-auto max-w-6xl scroll-mt-20 px-5 py-20 md:py-28">
      <div className="grid gap-8 md:grid-cols-[1fr_1.4fr]">
        <div>
          <p className="eyebrow text-muted-foreground">Perguntas frequentes</p>
          <h2 className="mt-3 text-3xl font-extrabold md:text-4xl">Antes de começar.</h2>
        </div>
        <Accordion type="single" collapsible defaultValue="q0" className="border-t-2 border-ink">
          {FAQS.map((f, i) => (
            <AccordionItem key={f.q} value={`q${i}`} className="border-b-2 border-ink">
              <AccordionTrigger className="py-5 text-lg font-bold hover:no-underline">{f.q}</AccordionTrigger>
              <AccordionContent className="text-base leading-relaxed text-muted-foreground">{f.a}</AccordionContent>
            </AccordionItem>
          ))}
        </Accordion>
      </div>
    </section>
  );
}
