import { useLayoutEffect, useRef, useState } from "react";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

const lineHeight = 20;

export function ScrollableText({ text }: { text: string }) {
  const body = useRef<HTMLPreElement>(null);
  const [overflowing, setOverflowing] = useState(false);
  const [linesBelow, setLinesBelow] = useState(0);

  const measure = () => {
    const element = body.current;
    if (!element) {
      return;
    }

    setOverflowing(element.scrollHeight > element.clientHeight + 1);
    setLinesBelow(Math.ceil(Math.max(0, element.scrollHeight - element.scrollTop - element.clientHeight - 1) / lineHeight));
  };

  useLayoutEffect(() => {
    measure();
    const element = body.current;
    if (!element || typeof ResizeObserver === "undefined") {
      return;
    }

    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, [text]);

  return (
    <div className="grid min-w-0">
      <pre
        ref={body}
        tabIndex={overflowing ? 0 : undefined}
        onScroll={measure}
        className="selectable m-0 max-h-[max(80px,calc(100vh-460px))] overflow-auto font-mono text-xs leading-5 whitespace-pre-wrap [overflow-wrap:anywhere]"
      >
        {text}
      </pre>
      {overflowing && (
        <p data-more-lines={linesBelow} className={cn("m-0 border-t border-line pt-1 text-xs", linesBelow > 0 ? "font-medium text-text" : "text-muted-foreground")}>
          {linesBelow > 0 ? t("pending.moreLines", { count: linesBelow }) : t("pending.endOfText")}
        </p>
      )}
    </div>
  );
}
