import { Moon, Sun } from "lucide-react";
import { Button } from "@/components/ui/button";
import { resolvedThemeStore, toggleTheme } from "../../features/appearance/appearanceStore";
import { useStore } from "../../state/createStore";
import { Hint } from "../Hint";

export function ThemeToggle() {
  const theme = useStore(resolvedThemeStore);
  const label = theme === "dark" ? "Use light theme" : "Use dark theme";
  return (
    <Hint label="Toggle theme" side="bottom">
      <Button variant="ghost" size="icon" aria-label={label} onClick={toggleTheme} className="hover:bg-raised">
        {theme === "dark" ? <Sun strokeWidth={1.8} /> : <Moon strokeWidth={1.8} />}
      </Button>
    </Hint>
  );
}
