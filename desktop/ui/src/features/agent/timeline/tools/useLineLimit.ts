import { useState } from "react";
import type { LineLimit } from "./LineLimit";

export const PREVIEW_LINES = 30;
export const MAX_LINES = 2000;

export function useLineLimit(total: number, preview: number = PREVIEW_LINES): LineLimit {
  const [all, setAll] = useState(false);
  const tooLarge = total > MAX_LINES;
  const visible = all && !tooLarge ? total : Math.min(total, preview);
  return {
    visible,
    hidden: total - visible,
    canExpand: !all && !tooLarge && total > preview,
    tooLarge,
    expand: () => setAll(true)
  };
}
