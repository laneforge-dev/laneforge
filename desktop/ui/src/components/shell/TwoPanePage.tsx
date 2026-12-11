import { useLayoutEffect, useRef, type ReactNode } from "react";
import { handleSidebarKeyDown } from "../sidebarKeyboard";

interface TwoPanePageProps {
  label: string;
  scrollKey: string;
  header?: ReactNode;
  footer?: ReactNode;
  tree: ReactNode;
  children: ReactNode;
}

const treeScrollPositions = new Map<string, number>();

export function TwoPanePage({ label, scrollKey, header, footer, tree, children }: TwoPanePageProps) {
  const treeRef = useRef<HTMLElement>(null);

  useLayoutEffect(() => {
    if (treeRef.current) {
      treeRef.current.scrollTop = treeScrollPositions.get(scrollKey) ?? 0;
    }
  }, [scrollKey]);

  return (
    <div className="grid h-full min-h-0 grid-cols-[var(--tree-width)_minmax(0,1fr)] [--tree-width:232px] max-[720px]:[--tree-width:212px]">
      <aside className="flex min-h-0 min-w-0 flex-col border-r border-line bg-[color-mix(in_srgb,var(--surface)_48%,var(--bg))]">
        {header && <div className="grid flex-none grid-cols-[minmax(0,1fr)] gap-2 border-b border-line px-2.5 pt-3 pb-2.5">{header}</div>}
        <nav
          ref={treeRef}
          aria-label={label}
          onKeyDown={handleSidebarKeyDown}
          onScroll={(event) => treeScrollPositions.set(scrollKey, event.currentTarget.scrollTop)}
          className="grid min-h-0 flex-1 content-start gap-0.5 overflow-x-hidden overflow-y-auto px-2.5 py-2.5"
        >
          {tree}
        </nav>
        {footer && <div className="flex-none border-t border-line px-2.5 py-2">{footer}</div>}
      </aside>
      <div className="flex min-h-0 min-w-0 flex-col">{children}</div>
    </div>
  );
}
