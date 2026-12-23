import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent, type ReactNode } from "react";
import { Check, ChevronDown } from "lucide-react";
import { SearchFieldFrame, searchInputClass } from "@/components/SearchField";
import { useSearchShortcut } from "@/components/keyboard/useSearchShortcut";
import { useFlipList } from "@/lib/motion";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { listRowClass } from "./listRow";
import { propertyChipClass } from "./Chip";

interface ChipOption {
  value: string;
  label: string;
}

interface ChipSelectProps {
  label: string;
  value: string;
  options: readonly ChipOption[];
  onChange: (value: string) => void;
  placeholder: string;
  searchLabel: string;
  icon?: ReactNode;
  disabled?: boolean;
  invalid?: boolean;
  mono?: boolean;
  testId?: string;
  side?: "top" | "bottom";
}

function filterChipOptions(options: readonly ChipOption[], query: string): ChipOption[] {
  const needle = query.trim().toLowerCase();
  return needle === "" ? [...options] : options.filter((option) => option.label.toLowerCase().includes(needle));
}

export function ChipSelect({ label, value, options, onChange, placeholder, searchLabel, icon, disabled = false, invalid = false, mono = false, testId, side = "bottom" }: ChipSelectProps) {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [active, setActive] = useState(0);
  const listId = useId();
  const list = useRef<HTMLDivElement>(null);
  const searchInput = useRef<HTMLInputElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(list, query.trim());
  const visible = useMemo(() => filterChipOptions(options, query), [options, query]);
  const activeIndex = Math.min(active, Math.max(visible.length - 1, 0));
  const current = options.find((option) => option.value === value);

  useEffect(() => {
    if (open) {
      setQuery("");
      const selected = options.findIndex((option) => option.value === value);
      setActive(selected >= 0 ? selected : 0);
    }
  }, [open]);

  useEffect(() => {
    list.current?.querySelector(`[data-index="${activeIndex}"]`)?.scrollIntoView?.({ block: "nearest" });
  }, [activeIndex, open]);

  const choose = (option: ChipOption) => {
    onChange(option.value);
    setOpen(false);
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.nativeEvent.isComposing) {
      return;
    }

    switch (event.key) {
      case "ArrowDown":
        event.preventDefault();
        setActive(visible.length === 0 ? 0 : (activeIndex + 1) % visible.length);
        break;
      case "ArrowUp":
        event.preventDefault();
        setActive(visible.length === 0 ? 0 : (activeIndex - 1 + visible.length) % visible.length);
        break;
      case "Enter":
        event.preventDefault();
        event.stopPropagation();
        if (visible[activeIndex]) {
          choose(visible[activeIndex]);
        }
        break;
    }
  };

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button
          type="button"
          size="xs"
          variant={open ? "selected" : "ghost"}
          disabled={disabled}
          aria-label={`${label}: ${current?.label ?? placeholder}`}
          aria-invalid={invalid || undefined}
          data-testid={testId}
          className={cn(propertyChipClass, "max-w-[220px]", open && "bg-raised", invalid && "border-destructive text-destructive")}
        >
          {icon}
          <span className={cn("min-w-0 truncate", !current && "text-muted-foreground", mono && "font-mono text-[11.5px]")}>{current?.label ?? placeholder}</span>
          <ChevronDown className="size-3 text-muted-foreground" aria-hidden="true" />
        </Button>
      </PopoverTrigger>
      <PopoverContent side={side} align="start" aria-label={label} className="w-[300px] max-w-[calc(100vw-24px)] p-0" onClick={(event) => event.stopPropagation()}>
        <div className="border-b border-line p-2">
          <SearchFieldFrame className="min-w-0">
            <Input
              autoFocus
              role="combobox"
              aria-expanded={visible.length > 0}
              aria-controls={visible.length > 0 ? listId : undefined}
              aria-activedescendant={visible[activeIndex] ? `${listId}-${activeIndex}` : undefined}
              ref={searchInput}
              aria-label={searchLabel}
              placeholder={searchLabel}
              value={query}
              autoComplete="off"
              spellCheck={false}
              className={`${searchInputClass} min-h-0 p-0`}
              onChange={(event) => {
                setQuery(event.target.value);
                setActive(0);
              }}
              onKeyDown={onKeyDown}
            />
          </SearchFieldFrame>
        </div>
        {visible.length > 0 ? (
          <div ref={list} id={listId} role="listbox" aria-label={label} className="grid max-h-64 gap-0.5 overflow-auto p-1">
            {visible.map((option, index) => {
              const selected = option.value === value;
              return (
                <div
                  key={option.value}
                  data-flip-key={option.value}
                  id={`${listId}-${index}`}
                  data-index={index}
                  role="option"
                  aria-selected={selected}
                  data-active={index === activeIndex || undefined}
                  className={cn(listRowClass, "cursor-pointer")}
                  onMouseMove={() => setActive(index)}
                  onClick={() => choose(option)}
                >
                  <Check className={cn("size-3.5 shrink-0", !selected && "invisible")} aria-hidden="true" />
                  <span className={cn("min-w-0 flex-1 truncate", mono && "font-mono text-[12px]")}>{option.label}</span>
                </div>
              );
            })}
          </div>
        ) : (
          <p className="m-0 px-3 py-2.5 text-xs text-muted-foreground">{t("common.noMatches")}</p>
        )}
      </PopoverContent>
    </Popover>
  );
}
