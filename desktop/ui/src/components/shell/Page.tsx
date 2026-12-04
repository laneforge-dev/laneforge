import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

interface PageProps {
  wide?: boolean;
  className?: string;
  children: ReactNode;
}

export function Page({ wide = false, className, children }: PageProps) {
  return (
    <div className="min-h-0 flex-1 overflow-y-auto">
      <div className={cn("mx-auto w-full p-[clamp(20px,3vw,32px)] max-[720px]:px-3.5 max-[720px]:py-[18px]", !wide && "max-w-[1180px]", className)}>
        {children}
      </div>
    </div>
  );
}
