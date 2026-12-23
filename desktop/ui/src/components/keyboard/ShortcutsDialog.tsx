import { useMemo, useRef, useState } from "react";
import { EmptyState } from "../EmptyState";
import { useFlipList } from "@/lib/motion";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Kbd } from "@/components/ui/kbd";
import { t } from "@/i18n";
import { useStore } from "../../state/createStore";
import { setShortcutsDialogOpen, shortcutsDialogStore } from "../../state/shortcutsDialog";
import { KeyCombo } from "./KeyCombo";
import { SearchFieldFrame } from "../SearchField";
import { shortcutGroups } from "./shortcutKeys";
import { useSearchShortcut } from "./useSearchShortcut";

function ShortcutsBody({ query, onQueryChange: setQuery }: { query: string; onQueryChange: (query: string) => void }) {
  const groups = useMemo(
    () =>
      shortcutGroups().map((group) => ({
        title: t(group.titleKey),
        scope: group.scopeKey ? t(group.scopeKey) : null,
        items: group.items.map((item) => ({ ...item, label: t(item.labelKey) }))
      })),
    []
  );
  const words = query.toLowerCase().split(/\s+/).filter(Boolean);
  const filtered = groups
    .map((group) => ({
      ...group,
      items: group.items.filter((item) => {
        const text = `${item.label} ${item.keys.join(" ")} ${item.alternative?.join(" ") ?? ""} ${group.title} ${group.scope ?? ""}`.toLowerCase();
        return words.every((word) => text.includes(word));
      })
    }))
    .filter((group) => group.items.length > 0);
  const searchInput = useRef<HTMLInputElement>(null);
  const results = useRef<HTMLDivElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(results, words.join(" "));

  return (
    <>
      <div className="flex flex-none items-center gap-2 px-3 py-2.5">
        <SearchFieldFrame className="w-full border-0 bg-transparent shadow-none">
          <Input
            ref={searchInput}
            aria-label={t("shortcuts.filter")}
            autoFocus
            placeholder={t("shortcuts.placeholder")}
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            className="min-h-0 flex-1 border-0 bg-transparent p-0 focus-visible:outline-none"
          />
        </SearchFieldFrame>
      </div>
      <div ref={results} role="group" tabIndex={0} aria-label={t("shortcuts.title")} className="max-h-[440px] min-h-0 overflow-y-auto px-1.5 pb-1.5 outline-none focus-ring-inset">
        {filtered.map((group) => (
          <section key={group.title} aria-label={group.title}>
            <h3 data-flip-key={`group/${group.title}`} className="flex items-baseline gap-1.5 px-2.5 pt-3 pb-1 text-[11px] font-medium text-muted-foreground">
              {group.title}
              {group.scope && <span className="font-normal text-faint">{group.scope}</span>}
            </h3>
            {group.items.map((item) => (
              <div key={`${item.label}-${item.keys.join("")}`} data-flip-key={`${group.title}/${item.label}-${item.keys.join("")}`} className="flex min-h-9 items-center gap-2.5 px-2.5 py-1.5 text-[13px]">
                <span className="min-w-0 flex-1 truncate">{item.label}</span>
                <KeyCombo keys={item.keys} sequence={item.sequence} />
                {item.alternative && (
                  <>
                    <span className="text-[11px] text-muted-foreground">{t("shortcuts.or")}</span>
                    <KeyCombo keys={item.alternative} />
                  </>
                )}
              </div>
            ))}
          </section>
        ))}
        {filtered.length === 0 && <EmptyState size="sm" title={t("shortcuts.empty", { query })} />}
      </div>
      <div className="flex flex-none items-center gap-3 px-3 py-2 text-[11px] text-muted-foreground">
        <span className="min-w-0 truncate">{t("shortcuts.singleKeyHint")}</span>
        <span className="ml-auto flex flex-none items-center gap-1">
          <Kbd>{t("shortcuts.escKey")}</Kbd>
          {t("shortcuts.close")}
        </span>
      </div>
    </>
  );
}

export function ShortcutsDialog() {
  const open = useStore(shortcutsDialogStore);
  const [query, setQuery] = useState("");
  const [shown, setShown] = useState(open);
  if (open !== shown) {
    setShown(open);
    if (open) {
      setQuery("");
    }
  }

  return (
    <Dialog open={open} onOpenChange={setShortcutsDialogOpen}>
      <DialogContent
        data-app-overlay=""
        showCloseButton={false}
        className="top-[16%] flex max-h-[calc(84vh-20px)] translate-y-0 flex-col gap-0 overflow-hidden p-0 sm:max-w-[640px]"
      >
        <DialogTitle className="sr-only">{t("shortcuts.title")}</DialogTitle>
        <DialogDescription className="sr-only">{t("shortcuts.description")}</DialogDescription>
        <ShortcutsBody query={query} onQueryChange={setQuery} />
      </DialogContent>
    </Dialog>
  );
}
