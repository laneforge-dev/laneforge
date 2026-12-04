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
  return (
    <ul
      id="slash-command-menu"
      role="listbox"
      aria-label={label}
      className="absolute bottom-[calc(100%+8px)] left-0 z-10 m-0 w-[min(360px,100%)] list-none overflow-hidden rounded-[var(--r-md)] border border-line-strong bg-surface p-2 shadow-overlay"
    >
      {items.map((item, index) => (
        <li
          key={item.id}
          id={`slash-command-${item.id}`}
          role="option"
          aria-selected={index === activeIndex}
          aria-current={item.current ? "true" : undefined}
          className="grid min-h-9 cursor-pointer grid-cols-[88px_minmax(0,1fr)_auto] items-center gap-2 rounded-sm px-3 text-[13px] aria-selected:bg-raised"
          onMouseDown={(event) => {
            event.preventDefault();
            item.pick();
          }}
          onMouseEnter={() => onHover(index)}
        >
          <code className="truncate text-xs text-text">{item.label}</code>
          <span className="truncate text-muted-foreground">{item.description}</span>
          {item.current && <span className="text-[11px] text-muted-foreground">Current</span>}
        </li>
      ))}
    </ul>
  );
}
