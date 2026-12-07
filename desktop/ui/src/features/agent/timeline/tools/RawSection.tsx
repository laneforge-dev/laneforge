import { cn } from "@/lib/utils";
import { codeBlockClass } from "./codeBlockClass";

interface RawSectionProps {
  title: string;
  text: string;
}

export function RawSection({ title, text }: RawSectionProps) {
  return (
    <section aria-label={title} className="min-w-0">
      <h4 className="m-0 mb-1 text-xs font-normal text-muted-foreground">{title}</h4>
      <pre className={cn(codeBlockClass, "max-h-80 overflow-auto")}>{text}</pre>
    </section>
  );
}
