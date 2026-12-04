import { useEffect, useRef, useState, type MouseEvent, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { cn } from "@/lib/utils";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";

export interface RailMenuItem {
  label: string;
  onSelect: () => void;
  destructive?: boolean;
}

interface RailItemMenuProps {
  label: string;
  items: RailMenuItem[];
  className?: string;
  children: ReactNode;
}

/** Wraps a sidebar row: a "⋯" button on hover and the same menu on right-click. */
export function RailItemMenu({ label, items, className, children }: RailItemMenuProps) {
  const [open, setOpen] = useState(false);
  const [contextPosition, setContextPosition] = useState<{ left: number; top: number } | null>(null);
  const contextMenuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!contextPosition) return;

    const closeOnPointerDown = (event: PointerEvent) => {
      if (!contextMenuRef.current?.contains(event.target as Node)) setContextPosition(null);
    };
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === "Escape") setContextPosition(null);
    };
    document.addEventListener("pointerdown", closeOnPointerDown);
    document.addEventListener("keydown", closeOnEscape);
    return () => {
      document.removeEventListener("pointerdown", closeOnPointerDown);
      document.removeEventListener("keydown", closeOnEscape);
    };
  }, [contextPosition]);

  if (items.length === 0) {
    return (
      <div className={cn("group/rail relative w-full min-w-0 max-w-full", className)} onContextMenu={(event) => event.preventDefault()}>
        {children}
      </div>
    );
  }

  const openOnContextMenu = (event: MouseEvent) => {
    event.preventDefault();
    const rowRect = event.currentTarget.getBoundingClientRect();
    const railRect = event.currentTarget.closest("nav")?.getBoundingClientRect() ?? rowRect;
    setContextPosition({
      left: Math.min(railRect.right + 4, window.innerWidth - 136),
      top: Math.min(rowRect.top, window.innerHeight - 44)
    });
  };

  return (
    <div className={cn("group/rail relative w-full min-w-0 max-w-full", className)} onContextMenu={openOnContextMenu}>
      {children}
      <DropdownMenu open={open} onOpenChange={setOpen}>
        <DropdownMenuTrigger asChild>
          <button
            type="button"
            aria-label={`More actions for ${label}`}
            className="absolute top-1/2 right-1 hidden size-5 -translate-y-1/2 cursor-pointer place-items-center rounded-[5px] bg-raised text-muted-foreground group-hover/rail:grid group-focus-within/rail:grid hover:text-text data-[state=open]:grid"
          >
            ⋯
          </button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start" side="right">
          {items.map((item) => (
            <DropdownMenuItem key={item.label} variant={item.destructive ? "destructive" : undefined} onSelect={item.onSelect}>
              {item.label}
            </DropdownMenuItem>
          ))}
        </DropdownMenuContent>
      </DropdownMenu>
      {contextPosition &&
        createPortal(
          <div
            ref={contextMenuRef}
            role="menu"
            aria-label={`More actions for ${label}`}
            className="fixed z-50 min-w-[8rem] overflow-hidden rounded-[var(--r-md)] border border-line-strong bg-surface p-1 text-text shadow-overlay"
            style={contextPosition}
          >
            {items.map((item) => (
              <button
                key={item.label}
                type="button"
                role="menuitem"
                data-variant={item.destructive ? "destructive" : undefined}
                className="relative flex min-h-8 w-full cursor-pointer items-center gap-2 rounded-sm px-2 py-1.5 text-left text-[13px] outline-hidden select-none hover:bg-accent hover:text-accent-foreground focus:bg-accent focus:text-accent-foreground data-[variant=destructive]:text-warn data-[variant=destructive]:hover:bg-warn-soft data-[variant=destructive]:hover:text-destructive data-[variant=destructive]:focus:bg-warn-soft data-[variant=destructive]:focus:text-destructive"
                onClick={() => {
                  setContextPosition(null);
                  item.onSelect();
                }}
              >
                {item.label}
              </button>
            ))}
          </div>,
          document.body
        )}
    </div>
  );
}
