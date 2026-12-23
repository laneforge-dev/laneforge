import { getCurrentWindow } from "@tauri-apps/api/window";
import { Copy, Minus, Square, X } from "lucide-react";
import { useEffect, useState, type ReactNode } from "react";
import { Hint } from "@/components/Hint";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

const controlClass = "h-[var(--app-topbar-height)] w-[46px] rounded-none border-0 hover:bg-raised hover:shadow-none active:scale-100";

function useMaximized(): boolean {
  const [maximized, setMaximized] = useState(false);

  useEffect(() => {
    const appWindow = getCurrentWindow();
    let active = true;
    const refresh = () => void appWindow.isMaximized().then((value) => active && setMaximized(value));
    refresh();
    const unlisten = appWindow.onResized(refresh);
    return () => {
      active = false;
      void unlisten.then((stop) => stop());
    };
  }, []);

  return maximized;
}

function WindowControl({ label, onClick, className = "", children }: { label: string; onClick: () => void; className?: string; children: ReactNode }) {
  return (
    <Hint label={label} side="bottom">
      <Button variant="ghost" tabIndex={-1} aria-label={label} onClick={onClick} className={cn(controlClass, className)}>
        {children}
      </Button>
    </Hint>
  );
}

export function WindowControls() {
  const maximized = useMaximized();
  const appWindow = getCurrentWindow();

  return (
    <div data-slot="window-controls" className="ml-1.5 flex h-full flex-none">
      <WindowControl label={t("window.minimize")} onClick={() => void appWindow.minimize()}>
        <Minus className="size-4" strokeWidth={1.4} aria-hidden="true" />
      </WindowControl>
      <WindowControl label={t(maximized ? "window.restore" : "window.maximize")} onClick={() => void appWindow.toggleMaximize()}>
        {maximized ? <Copy className="size-3.5 -scale-x-100" strokeWidth={1.4} aria-hidden="true" /> : <Square className="size-3.5" strokeWidth={1.4} aria-hidden="true" />}
      </WindowControl>
      <WindowControl label={t("window.close")} onClick={() => void appWindow.close()} className="hover:bg-[#c42b1c] hover:text-white focus-visible:bg-[#c42b1c] focus-visible:text-white">
        <X className="size-4" strokeWidth={1.4} aria-hidden="true" />
      </WindowControl>
    </div>
  );
}
