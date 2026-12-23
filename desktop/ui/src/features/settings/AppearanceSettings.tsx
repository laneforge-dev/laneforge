import { useState } from "react";
import { RotateCcw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { ColorPicker } from "@/features/settings/ColorPicker";
import { SettingsRow } from "@/components/settings/SettingsRow";
import { Segmented } from "@/components/Segmented";
import { t } from "@/i18n";
import { useStore } from "../../state/createStore";
import { appearanceStore, resolvedThemeStore, setAppearance, type ThemeMode } from "../../domain/appearance/appearanceStore";
import { readTokenColor } from "../../domain/appearance/readTokenColor";
import { RowCard } from "./ToolCard";


const themeModes: ThemeMode[] = ["light", "dark", "auto"];

function ModeSettings() {
  const mode = useStore(appearanceStore).mode;
  return (
    <SettingsRow label={t("settings.appearance.mode")} info={t("settings.appearance.modeInfo")}>
      <Segmented
        label={t("settings.appearance.mode")}
        value={mode}
        onChange={(next) => setAppearance({ mode: next })}
        options={themeModes.map((value) => ({ value, label: t(`settings.appearance.mode.${value}`) }))}
      />
    </SettingsRow>
  );
}

function saveAccent(accent: string | null): void {
  if (accent === appearanceStore.get().accent) {
    return;
  }

  setAppearance({ accent });
}

const balancedAccents = ["#5b8def", "#2a9db0", "#3fa37a", "#b8a03a", "#c0569a", "#8a6fd6"];

function AccentSettings() {
  const accent = useStore(appearanceStore).accent;
  useStore(resolvedThemeStore);
  const [open, setOpen] = useState(false);
  const defaultColor = readTokenColor("--text", "#000000").slice(0, 7);
  const shown = accent ?? defaultColor;
  const presets = [
    { value: defaultColor, label: t("settings.appearance.accentDefault") },
    ...balancedAccents.filter((color) => color !== defaultColor).map((color) => ({ value: color, label: color }))
  ];

  return (
    <SettingsRow label={t("settings.appearance.accent")} info={t("settings.appearance.accentInfo")}>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button type="button" size="sm" variant={open ? "selected" : "ghost"} aria-label={t("settings.appearance.accentTrigger", { value: shown })} className="font-normal">
            <span aria-hidden="true" className="size-4 rounded-[3px] border border-line-strong" style={{ background: shown }} />
            <span className="font-mono text-text">{shown}</span>
          </Button>
        </PopoverTrigger>
        <PopoverContent align="end" aria-label={t("settings.appearance.accentPicker")} className="w-64 p-3">
          <ColorPicker value={shown} presets={presets} onChange={(color) => saveAccent(color === defaultColor ? null : color)} />
        </PopoverContent>
      </Popover>
      <Tooltip>
        <TooltipTrigger asChild>
          <Button type="button" size="icon-sm" variant="ghost" aria-label={t("settings.appearance.accentReset")} disabled={accent === null} onClick={() => saveAccent(null)}>
            <RotateCcw />
          </Button>
        </TooltipTrigger>
        <TooltipContent>{t("settings.appearance.accentReset")}</TooltipContent>
      </Tooltip>
    </SettingsRow>
  );
}

export function ThemeSettings() {
  return (
    <RowCard>
      <ModeSettings />
    </RowCard>
  );
}

export function AppearanceSettings() {
  return (
    <RowCard>
      <AccentSettings />
    </RowCard>
  );
}
