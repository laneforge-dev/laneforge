import { Moon, Sun } from "lucide-react";
import { t } from "@/i18n";
import { resolvedThemeStore, toggleTheme } from "../../domain/appearance/appearanceStore";
import { useStore } from "../../state/createStore";
import { HeaderAction } from "../HeaderAction";
import { commandKeys } from "../keyboard/shortcutKeys";

export function ThemeToggle() {
  const theme = useStore(resolvedThemeStore);
  const label = theme === "dark" ? t("theme.useLight") : t("theme.useDark");
  return (
    <HeaderAction
      label={label}
      icon={theme === "dark" ? <Sun strokeWidth={1.8} aria-hidden="true" /> : <Moon strokeWidth={1.8} aria-hidden="true" />}
      keys={commandKeys("toggle-theme")?.keys}
      size="icon-sm"
      className="size-8"
      onClick={toggleTheme}
    />
  );
}
