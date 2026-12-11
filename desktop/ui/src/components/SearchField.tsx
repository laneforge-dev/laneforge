import { Search, X } from "lucide-react";
import { useEffect, useRef } from "react";
import { Kbd } from "@/components/ui/kbd";
import { keyLabel } from "../lib/keys";

interface SearchFieldProps {
  value: string;
  onChange: (value: string) => void;
  label?: string;
  className?: string;
}

export function SearchField({ value, onChange, label = "Search files", className = "w-60" }: SearchFieldProps) {
  const input = useRef<HTMLInputElement>(null);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.metaKey || event.ctrlKey) && event.key === "f") {
        event.preventDefault();
        input.current?.focus();
        input.current?.select();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);

  return (
    <label className={`flex min-h-9 ${className} items-center gap-2 rounded-sm border border-line-strong bg-surface px-3 focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-ring`}>
      <Search className="size-3.5 shrink-0 text-muted-foreground" aria-hidden="true" />
      <input
        ref={input}
        type="text"
        aria-label={label}
        value={value}
        placeholder={label}
        autoCapitalize="none"
        autoCorrect="off"
        spellCheck={false}
        className="min-w-0 flex-1 border-0 bg-transparent text-text outline-none placeholder:text-faint"
        onChange={(event) => onChange(event.target.value)}
        onKeyDown={(event) => {
          if (event.key === "Escape") {
            onChange("");
            event.currentTarget.blur();
          }
        }}
      />
      {value ? (
        <button type="button" className="flex size-4 items-center justify-center p-0 text-muted-foreground hover:text-foreground" aria-label="Clear search" onClick={() => onChange("")}>
          <X className="size-3.5" aria-hidden="true" />
        </button>
      ) : (
        <Kbd>{keyLabel({ key: "F", mod: true })}</Kbd>
      )}
    </label>
  );
}
