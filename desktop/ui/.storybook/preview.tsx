import "../src/design/css/tokens.css";
import "../src/design/css/themes.css";
import "../src/design/css/base.css";
import "../src/styles/app.css";
import "./storybook.css";
import type { Decorator, Preview } from "@storybook/react-vite";
import { TooltipProvider } from "../src/components/ui/tooltip";
import { keepOnlyDrafts } from "../src/domain/drafts/drafts";
import { resetSidebars } from "../src/state/sidebar";

const withAppearance: Decorator = (Story, context) => {
  const root = document.documentElement;
  root.setAttribute("data-theme", context.globals.theme);
  const fullscreen = context.parameters.layout === "fullscreen";
  return (
    <TooltipProvider>
      <div className={fullscreen ? "bg-bg text-text" : "bg-bg p-6 text-text"}>
        <Story />
      </div>
    </TooltipProvider>
  );
};

const preview: Preview = {
  decorators: [withAppearance],
  beforeEach: ({ parameters }) => {
    keepOnlyDrafts("session", []);
    keepOnlyDrafts("lane", []);
    keepOnlyDrafts("input", []);
    return resetSidebars({ narrow: parameters.narrowWindow === true });
  },
  initialGlobals: { theme: "dark" },
  globalTypes: {
    theme: {
      description: "Theme",
      toolbar: {
        title: "Theme",
        icon: "circlehollow",
        dynamicTitle: true,
        items: [
          { value: "light", title: "Light", icon: "sun" },
          { value: "dark", title: "Dark", icon: "moon" }
        ]
      }
    }
  },
  parameters: {
    layout: "centered",
    backgrounds: { disabled: true },
    controls: { matchers: { color: /(background|color)$/i } },
    a11y: { test: "error" },
    docs: { toc: true }
  },
  tags: ["autodocs"]
};

export default preview;
