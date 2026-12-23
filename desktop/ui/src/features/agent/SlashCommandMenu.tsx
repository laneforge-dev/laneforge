import { useRef } from "react";
import { t } from "@/i18n";
import { InlineCode } from "../../components/Code";

export interface SlashMenuItem {
  id: string;
  label: string;
  description: string;
  current?: boolean;
  pick: () => void;
}

interface SlashCommandMenuProps {
  label: string;
  items: SlashMenuItem[];
  activeIndex: number;
  onHover: (index: number) => void;
}

export function SlashCommandMenu({ label, items, activeIndex, onHover }: SlashCommandMenuProps) {
  const pointer = useRef<{ x: number; y: number } | null>(null);
  return (
    <ul
      id="slash-command-menu"
      role="listbox"
      aria-label={label}
      data-side="top"
      className="pop-from-side absolute bottom-[calc(100%+8px)] left-0 z-10 m-0 grid origin-bottom-left animate-pop-in w-[min(440px,100%)] list-none grid-cols-[max-content_minmax(0,1fr)_auto] gap-x-3 overflow-hidden rounded-lg bg-surface p-1.5 shadow-overlay"
    >
      {items.map((item, index) => (
        <li
          key={item.id}
          id={`slash-command-${item.id}`}
          role="option"
          aria-selected={index === activeIndex}
          data-active={index === activeIndex || undefined}
          aria-current={item.current ? "true" : undefined}
          className="col-span-3 grid min-h-9 cursor-pointer grid-cols-subgrid items-center gap-3 rounded-md px-2.5 py-1.5 text-[13px] data-[active=true]:active-row"
          onMouseDown={(event) => {
            event.preventDefault();
            item.pick();
          }}
          onMouseMove={({ screenX: x, screenY: y }) => {
            const previous = pointer.current;
            pointer.current = { x, y };
            if (previous && (previous.x !== x || previous.y !== y)) {
              onHover(index);
            }
          }}
        >
          <InlineCode className="w-fit whitespace-nowrap">{item.label}</InlineCode>
          <span className="leading-snug text-muted-foreground">{item.description}</span>
          {item.current && <span className="text-[11px] text-muted-foreground">{t("agent.chat.slash.current")}</span>}
        </li>
      ))}
    </ul>
  );
}
