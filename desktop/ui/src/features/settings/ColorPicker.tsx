import { useId, useRef, useState, type KeyboardEvent, type PointerEvent } from "react";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { hexToHsv, hexToRgb, hsvToHex, parseAccentColor, parseRgbChannel, rgbToHex, type HsvColor, type RgbChannels } from "../../domain/appearance/accentColor";
import { hueAt, saturationValueAt, stepHue, stepSaturationValue, type Bounds } from "./colorPickerMath";
import { Segmented } from "../../components/Segmented";
import { SwatchGroup } from "../../components/SwatchGroup";

interface ColorPreset {
  value: string;
  label: string;
}

interface ColorPickerProps {
  value: string;
  presets: ColorPreset[];
  onChange: (color: string) => void;
  className?: string;
}

type ColorFormat = "hex" | "rgb";

type RgbDraft = [string, string, string];

const channelKeys = ["red", "green", "blue"] as const;

const fullHex = /^#?[0-9a-f]{6}$/i;

const hueSpectrum = "linear-gradient(to right, #f00 0%, #ff0 17%, #0f0 33%, #0ff 50%, #00f 67%, #f0f 83%, #f00 100%)";

const knobClass = "pointer-events-none absolute size-3.5 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-white shadow-[0_0_0_1px_rgb(0_0_0/0.45),0_1px_3px_rgb(0_0_0/0.35)]";

function rgbDraftOf(color: string): RgbDraft {
  return hexToRgb(color).map(String) as RgbDraft;
}

function keepHue(next: HsvColor, previous: HsvColor): HsvColor {
  return next.saturation === 0 || next.value === 0 ? { ...next, hue: previous.hue } : next;
}

function parseRgbDraft(draft: RgbDraft): RgbChannels | null {
  const channels = draft.map(parseRgbChannel);
  return channels.every((channel) => channel !== null) ? (channels as RgbChannels) : null;
}

function percent(part: number): number {
  return Math.round(part * 100);
}

function useDrag(onPoint: (bounds: Bounds, x: number, y: number) => void) {
  const dragging = useRef(false);
  const point = (event: PointerEvent<HTMLDivElement>) => onPoint(event.currentTarget.getBoundingClientRect(), event.clientX, event.clientY);
  const stop = () => {
    dragging.current = false;
  };

  return {
    onPointerDown: (event: PointerEvent<HTMLDivElement>) => {
      if (event.button !== 0) {
        return;
      }

      event.preventDefault();
      dragging.current = true;
      event.currentTarget.setPointerCapture?.(event.pointerId);
      event.currentTarget.focus({ preventScroll: true });
      point(event);
    },
    onPointerMove: (event: PointerEvent<HTMLDivElement>) => {
      if (dragging.current) {
        point(event);
      }
    },
    onPointerUp: stop,
    onPointerCancel: stop,
    onLostPointerCapture: stop
  };
}

export function ColorPicker({ value, presets, onChange, className }: ColorPickerProps) {
  const id = useId();
  const [shownValue, setShownValue] = useState(value);
  const [color, setColor] = useState(() => hexToHsv(value));
  const [format, setFormat] = useState<ColorFormat>("hex");
  const [hexDraft, setHexDraft] = useState(value);
  const [rgbDraft, setRgbDraft] = useState(() => rgbDraftOf(value));
  const [error, setError] = useState<string | null>(null);

  if (shownValue !== value) {
    setShownValue(value);
    setColor(keepHue(hexToHsv(value), color));
    setHexDraft(value);
    setRgbDraft(rgbDraftOf(value));
    setError(null);
  }

  const current = hsvToHex(color);
  const errorId = `${id}-error`;

  const publish = (hex: string, next: HsvColor) => {
    setShownValue(hex);
    setColor(next);
    if (hex !== value) {
      onChange(hex);
    }
  };

  const applyHsv = (next: HsvColor) => {
    const hex = hsvToHex(next);
    setHexDraft(hex);
    setRgbDraft(rgbDraftOf(hex));
    setError(null);
    publish(hex, next);
  };

  const applyHex = (hex: string, drafts: { hex?: boolean; rgb?: boolean }) => {
    if (drafts.hex) {
      setHexDraft(hex);
    }
    if (drafts.rgb) {
      setRgbDraft(rgbDraftOf(hex));
    }
    setError(null);
    publish(hex, keepHue(hexToHsv(hex), color));
  };

  const area = useDrag((bounds, x, y) => applyHsv(saturationValueAt(color, bounds, x, y)));
  const hue = useDrag((bounds, x) => applyHsv(hueAt(color, bounds, x)));

  const onAreaKey = (event: KeyboardEvent<HTMLDivElement>) => {
    const next = stepSaturationValue(color, event.key, event.shiftKey);
    if (next) {
      event.preventDefault();
      applyHsv(next);
    }
  };

  const onHueKey = (event: KeyboardEvent<HTMLDivElement>) => {
    const next = stepHue(color, event.key, event.shiftKey);
    if (next) {
      event.preventDefault();
      applyHsv(next);
    }
  };

  const changeHex = (draft: string) => {
    setHexDraft(draft);
    setError(null);
    const parsed = fullHex.test(draft.trim()) ? parseAccentColor(draft) : null;
    if (parsed) {
      applyHex(parsed, { rgb: true });
    }
  };

  const commitHex = () => {
    const parsed = parseAccentColor(hexDraft);
    if (!parsed) {
      setError(t("colorPicker.hexInvalid"));
      return;
    }

    applyHex(parsed, { hex: true, rgb: true });
  };

  const changeChannel = (index: number, draft: string) => {
    const next = rgbDraft.map((channel, position) => (position === index ? draft : channel)) as RgbDraft;
    setRgbDraft(next);
    setError(null);
    const channels = parseRgbDraft(next);
    if (channels) {
      applyHex(rgbToHex(channels), { hex: true });
    }
  };

  const commitRgb = () => {
    const channels = parseRgbDraft(rgbDraft);
    if (!channels) {
      setError(t("colorPicker.rgbInvalid"));
      return;
    }

    applyHex(rgbToHex(channels), { hex: true, rgb: true });
  };

  const commitOnEnter = (commit: () => void) => (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === "Enter") {
      event.preventDefault();
      commit();
    }
  };

  const fieldProps = {
    "aria-invalid": error ? true : undefined,
    "aria-describedby": error ? errorId : undefined,
    autoComplete: "off",
    spellCheck: false
  } as const;

  return (
    <div className={cn("grid gap-3", className)}>
      <div
        role="slider"
        tabIndex={0}
        aria-label={t("colorPicker.area")}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={percent(color.saturation)}
        aria-valuetext={t("colorPicker.areaValue", { saturation: percent(color.saturation), brightness: percent(color.value) })}
        data-testid="color-picker-area"
        className="relative h-[140px] cursor-crosshair touch-none rounded-sm outline-none select-none focus-ring"
        style={{ background: `linear-gradient(to top, #000, transparent), linear-gradient(to right, #fff, hsl(${color.hue} 100% 50%))` }}
        onKeyDown={onAreaKey}
        {...area}
      >
        <span aria-hidden="true" className={knobClass} style={{ left: `${color.saturation * 100}%`, top: `${(1 - color.value) * 100}%`, background: current }} />
      </div>
      <div
        role="slider"
        tabIndex={0}
        aria-label={t("colorPicker.hue")}
        aria-orientation="horizontal"
        aria-valuemin={0}
        aria-valuemax={359}
        aria-valuenow={Math.round(color.hue)}
        aria-valuetext={t("colorPicker.hueValue", { hue: Math.round(color.hue) })}
        data-testid="color-picker-hue"
        className="relative h-3 cursor-pointer touch-none rounded-full outline-none select-none focus-ring"
        style={{ background: hueSpectrum }}
        onKeyDown={onHueKey}
        {...hue}
      >
        <span aria-hidden="true" className={cn(knobClass, "top-1/2")} style={{ left: `${(color.hue / 359) * 100}%`, background: `hsl(${color.hue} 100% 50%)` }} />
      </div>
      <div className="flex items-center justify-between gap-2">
        <Segmented
          compact
          label={t("colorPicker.format")}
          value={format}
          onChange={(next) => {
            setFormat(next);
            setHexDraft(value);
            setRgbDraft(rgbDraftOf(value));
            setError(null);
          }}
          options={[
            { value: "hex", label: t("colorPicker.format.hex") },
            { value: "rgb", label: t("colorPicker.format.rgb") }
          ]}
        />
        <span aria-hidden="true" data-testid="color-picker-preview" className="size-7 rounded-sm border border-line-strong" style={{ background: current }} />
      </div>
      <div className="grid gap-1">
        {format === "hex" ? (
          <Input
            {...fieldProps}
            aria-label={t("colorPicker.hex")}
            value={hexDraft}
            className="h-8 min-h-0 font-mono"
            onChange={(event) => changeHex(event.target.value)}
            onBlur={commitHex}
            onKeyDown={commitOnEnter(commitHex)}
          />
        ) : (
          <div className="grid grid-cols-3 gap-2">
            {channelKeys.map((channel, index) => (
              <label key={channel} className="grid gap-1 text-xs text-muted-foreground">
                <span aria-hidden="true">{t(`colorPicker.channel.${channel}.short`)}</span>
                <Input
                  {...fieldProps}
                  aria-label={t(`colorPicker.channel.${channel}`)}
                  inputMode="numeric"
                  maxLength={3}
                  value={rgbDraft[index]}
                  className="h-8 min-h-0 font-mono"
                  onChange={(event) => changeChannel(index, event.target.value)}
                  onBlur={commitRgb}
                  onKeyDown={commitOnEnter(commitRgb)}
                />
              </label>
            ))}
          </div>
        )}
        {error && (
          <p id={errorId} role="alert" className="text-xs text-destructive">
            {error}
          </p>
        )}
      </div>
      <SwatchGroup
        label={t("colorPicker.presets")}
        swatches={presets.map((preset) => ({ value: preset.value, label: preset.label }))}
        value={presets.some((preset) => preset.value === value) ? value : null}
        onChange={(preset) => applyHex(preset, { hex: true, rgb: true })}
        className="justify-between gap-1"
      />
    </div>
  );
}
