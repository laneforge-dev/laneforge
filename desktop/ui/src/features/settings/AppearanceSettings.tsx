import { Segmented } from "../../components/Segmented";
import { Select } from "../../components/Select";
import { useStore } from "../../state/createStore";
import { codeFonts, palettes, themeModes, uiFonts, type CodeFont, type Palette, type UiFont } from "../appearance/appearanceOptions";
import { appearanceStore, setAppearance } from "../appearance/appearanceStore";
import { SettingsRow } from "./SettingsRow";
import { SettingsSection } from "./SettingsSection";

const controlClass = "w-[220px] max-[780px]:w-full";
const previewClass = "mt-2 rounded-sm border border-line bg-raised px-3 py-2 text-sm font-normal text-text [overflow-wrap:anywhere]";

export function AppearanceSettings() {
  const appearance = useStore(appearanceStore);
  const credit = palettes.find((palette) => palette.id === appearance.palette)?.credit;

  return (
    <SettingsSection id="settings-appearance" title="Appearance" description="Changes apply right away on every screen.">
      <SettingsRow label="Appearance" description={
          appearance.mode === "light"
            ? "Always use the light variant."
            : appearance.mode === "dark"
              ? "Always use the dark variant."
              : "Auto follows the system setting."
        }>
        <Segmented
          label="Appearance"
          value={appearance.mode}
          onChange={(mode) => setAppearance({ mode })}
          className={controlClass}
          options={themeModes.map((mode) => ({ value: mode.id, label: mode.label }))}
        />
      </SettingsRow>
      <SettingsRow
        label="Theme"
        htmlFor="settings-theme"
        description={
          <>
            Each theme has a light and a dark variant.
            {credit && <span className="block">{credit}</span>}
          </>
        }
      >
        <Select
          id="settings-theme"
          className={controlClass}
          value={appearance.palette}
          onChange={(event) => setAppearance({ palette: event.target.value as Palette })}
        >
          {palettes.map((palette) => (
            <option key={palette.id} value={palette.id}>
              {palette.label}
            </option>
          ))}
        </Select>
      </SettingsRow>
      <SettingsRow
        label="UI font"
        htmlFor="settings-ui-font"
        description={
          <>
            Labels, navigation, and messages.
            <span className={`${previewClass} block`} style={{ fontFamily: "var(--font-ui)" }}>
              Review 3 changes before the agent continues.
            </span>
          </>
        }
      >
        <Select
          id="settings-ui-font"
          className={controlClass}
          value={appearance.uiFont}
          onChange={(event) => setAppearance({ uiFont: event.target.value as UiFont })}
        >
          {uiFonts.map((font) => (
            <option key={font.id} value={font.id}>
              {font.label}
            </option>
          ))}
        </Select>
      </SettingsRow>
      <SettingsRow
        label="Code font"
        htmlFor="settings-code-font"
        description={
          <>
            Branches, paths, costs, diffs, and code.
            <span className={`${previewClass} block font-mono`}>
              lf/oauth-refresh · ~/code/laneforge · $12.48 · <span className="text-good">+42</span>{" "}
              <span className="text-warn">−7</span>
            </span>
            {appearance.codeFont === "iosevka" && (
              <span className="mt-1 block">Iosevka is not bundled. Install it locally; until then the system monospace font is used.</span>
            )}
          </>
        }
      >
        <Select
          id="settings-code-font"
          className={controlClass}
          value={appearance.codeFont}
          onChange={(event) => setAppearance({ codeFont: event.target.value as CodeFont })}
        >
          {codeFonts.map((font) => (
            <option key={font.id} value={font.id}>
              {font.label}
            </option>
          ))}
        </Select>
      </SettingsRow>
    </SettingsSection>
  );
}
