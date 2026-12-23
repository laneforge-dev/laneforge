import { useRef, useState, type KeyboardEvent, type MouseEvent, type ReactNode } from "react";
import { t } from "@/i18n";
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

interface MenuAnchor {
  left: number;
  top: number;
}

function opensFromKeyboard(event: KeyboardEvent) {
  return event.key === "ContextMenu" || (event.key === "F10" && event.shiftKey);
}

export function RailItemMenu({ label, items, className, children }: RailItemMenuProps) {
  const [anchor, setAnchor] = useState<MenuAnchor | null>(null);
  const rowRef = useRef<HTMLElement | null>(null);

  if (items.length === 0) {
    return (
      <div className={cn("relative w-full min-w-0 max-w-full", className)} onContextMenu={(event) => event.preventDefault()}>
        {children}
      </div>
    );
  }

  const openAt = (wrapper: HTMLElement) => {
    const rowRect = wrapper.getBoundingClientRect();
    const railRect = wrapper.closest("nav")?.getBoundingClientRect() ?? rowRect;
    rowRef.current = wrapper.querySelector<HTMLElement>("[data-sidebar-item]") ?? wrapper;
    setAnchor({ left: railRect.right + 4, top: rowRect.top });
  };

  const openOnContextMenu = (event: MouseEvent<HTMLDivElement>) => {
    event.preventDefault();
    openAt(event.currentTarget);
  };

  const openOnKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (!opensFromKeyboard(event) || !event.currentTarget.contains(event.target as Node)) {
      return;
    }
    event.preventDefault();
    openAt(event.currentTarget);
  };

  const restoreFocus = (event: Event) => {
    event.preventDefault();
    const active = document.activeElement;
    if (!active || active === document.body) {
      rowRef.current?.focus();
    }
  };

  return (
    <div
      className={cn("relative w-full min-w-0 max-w-full", className)}
      onContextMenu={openOnContextMenu}
      onKeyDown={openOnKeyDown}
    >
      {children}
      <DropdownMenu modal={false} open={anchor !== null} onOpenChange={(open) => !open && setAnchor(null)}>
        <DropdownMenuTrigger asChild>
          <span
            aria-hidden="true"
            className="pointer-events-none fixed size-0"
            style={anchor ? { left: anchor.left, top: anchor.top } : undefined}
          />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          aria-label={t("tree.moreActions", { label })}
          aria-labelledby={undefined}
          align="start"
          side="bottom"
          sideOffset={0}
          onCloseAutoFocus={restoreFocus}
        >
          {items.map((item) => (
            <DropdownMenuItem key={item.label} variant={item.destructive ? "destructive" : undefined} onSelect={item.onSelect}>
              {item.label}
            </DropdownMenuItem>
          ))}
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  );
}
