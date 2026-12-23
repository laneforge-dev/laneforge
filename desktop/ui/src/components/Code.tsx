import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

export function CodeBlock({ className, ...props }: ComponentProps<"pre">) {
  return (
    <pre
      data-slot="code-block"
      className={cn("selectable m-0 max-h-48 overflow-auto rounded-md bg-surface p-2.5 font-mono text-xs leading-relaxed whitespace-pre-wrap text-text", className)}
      {...props}
    />
  );
}

export function InlineCode({ className, ...props }: ComponentProps<"code">) {
  return <code data-slot="inline-code" className={cn("rounded-sm bg-surface px-1.5 py-0.5 font-mono text-xs text-text", className)} {...props} />;
}
