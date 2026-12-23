import type { ReactNode } from "react";
import { InlineCode } from "../../../components/Code";

export function PlainMono({ children }: { children: ReactNode }) {
  return <InlineCode className="bg-transparent px-0 [overflow-wrap:anywhere]">{children}</InlineCode>;
}
