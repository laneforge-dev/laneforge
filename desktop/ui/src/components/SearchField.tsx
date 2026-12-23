import { Search, X } from "lucide-react";
import { useRef, type KeyboardEvent, type ReactNode, type RefObject } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Kbd } from "@/components/ui/kbd";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { keyLabel } from "../lib/keys";
import { searchShortcut, useSearchShortcut } from "./keyboard/useSearchShortcut";

export function SearchFieldFrame({ className = "w-60", children }: { className?: string; children: ReactNode }) {
  return (
    <label className={cn("flex min-h-9 items-center gap-2 rounded-md border border-divider bg-raised/60 px-3 focus-border-within", className)}>
      <Search className="size-3.5 shrink-0 text-muted-foreground" aria-hidden="true" />
      {children}
    </label>
  );
}

export const searchInputClass = "min-w-0 flex-1 border-0 bg-transparent text-text outline-none placeholder:text-faint";

export function clearOrBlurOnEscape(event: KeyboardEvent<HTMLInputElement>, value: string, onChange: (value: string) => void) {
  if (event.key !== "Escape") {
    return;
  }

  if (value) {
    event.preventDefault();
    onChange("");
    return;
  }

  event.currentTarget.blur();
}

interface SearchFieldProps {
  value: string;
  onChange: (value: string) => void;
  label?: string;
  placeholder?: string;
  className?: string;
  inputRef?: RefObject<HTMLInputElement | null>;
  primary?: boolean;
  onKeyDown?: (event: KeyboardEvent<HTMLInputElement>) => void;
}

export function SearchField({ value, onChange, label = t("search.files"), placeholder = label, className = "w-60", inputRef, primary = false, onKeyDown }: SearchFieldProps) {
  const ownInput = useRef<HTMLInputElement>(null);
  const input = inputRef ?? ownInput;
  const hintShown = useSearchShortcut(input, { primary });

  return (
    <SearchFieldFrame className={className}>
      <Input
        ref={input}
        type="text"
        aria-label={label}
        value={value}
        placeholder={placeholder}
        className="min-h-0 flex-1 border-0 bg-transparent p-0 focus-visible:outline-none"
        onChange={(event) => onChange(event.target.value)}
        onKeyDown={(event) => {
          clearOrBlurOnEscape(event, value, onChange);
          onKeyDown?.(event);
        }}
      />
      {value ? (
        <Button
          type="button"
          variant="ghost"
          size="icon-xs"
          aria-label={t("common.clearSearch")}
          onClick={() => {
            onChange("");
            input.current?.focus();
          }}
        >
          <X aria-hidden="true" />
        </Button>
      ) : (
        hintShown && <Kbd>{keyLabel(searchShortcut)}</Kbd>
      )}
    </SearchFieldFrame>
  );
}
