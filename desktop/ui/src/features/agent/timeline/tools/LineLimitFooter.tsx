import type { LineLimit } from "./LineLimit";
import { MAX_LINES } from "./useLineLimit";

interface LineLimitFooterProps {
  limit: LineLimit;
  total: number;
}

export function LineLimitFooter({ limit, total }: LineLimitFooterProps) {
  if (limit.canExpand) {
    return (
      <button
        type="button"
        onClick={limit.expand}
        className="mt-1 cursor-pointer rounded-[5px] px-1.5 py-0.5 text-xs text-muted-foreground hover:bg-raised hover:text-text"
      >
        Show all {total.toLocaleString()} lines
      </button>
    );
  }

  if (limit.tooLarge) {
    return (
      <p className="mt-1 text-xs text-muted-foreground">
        {total.toLocaleString()} lines, more than {MAX_LINES.toLocaleString()}. The raw payload has the full content.
      </p>
    );
  }

  return null;
}
