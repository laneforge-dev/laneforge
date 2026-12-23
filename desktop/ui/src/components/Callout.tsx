import type { ComponentProps, ReactNode } from "react";
import { CircleAlert, Info } from "lucide-react";
import { cn } from "@/lib/utils";
import { StatusIcon } from "./StatusIcon";

interface CalloutProps extends Omit<ComponentProps<"div">, "title"> {
  tone?: "neutral" | "warning" | "error";
  title?: ReactNode;
  action?: ReactNode;
}

export function Callout({ tone = "neutral", title, action, className, children, ...props }: CalloutProps) {
  return (
    <div
      data-slot="callout"
      data-tone={tone}
      className={cn("flex min-w-0 items-start gap-2.5 rounded-lg bg-raised/60 px-3.5 py-3 text-[13px]", className)}
      {...props}
    >
      {tone === "neutral" ? <Info aria-hidden="true" className="mt-0.5 size-3.5 flex-none text-muted-foreground" /> : <StatusIcon tone={tone} icon={tone === "error" ? CircleAlert : undefined} className="mt-0.5" />}
      <div className="grid min-w-0 flex-1 gap-1">
        {title && <p className="m-0 font-medium text-text">{title}</p>}
        {children && <div className="min-w-0 text-muted-foreground">{children}</div>}
      </div>
      {action && <div className="flex flex-none flex-wrap items-center gap-1.5">{action}</div>}
    </div>
  );
}
