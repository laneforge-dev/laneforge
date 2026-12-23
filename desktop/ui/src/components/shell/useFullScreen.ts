import { getCurrentWindow } from "@tauri-apps/api/window";
import { useEffect, useState } from "react";
import { isTauri } from "../../api/hostConnection";

export function useFullScreen(enabled: boolean): boolean {
  const [fullScreen, setFullScreen] = useState(false);

  useEffect(() => {
    if (!enabled || !isTauri()) {
      return;
    }

    const appWindow = getCurrentWindow();
    let active = true;
    const refresh = () => void appWindow.isFullscreen().then((value) => active && setFullScreen(value));
    refresh();
    const unlisten = appWindow.onResized(refresh);
    return () => {
      active = false;
      void unlisten.then((stop) => stop());
    };
  }, [enabled]);

  return enabled && fullScreen;
}
