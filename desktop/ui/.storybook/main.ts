import type { StorybookConfig } from "@storybook/react-vite";
import tailwindcss from "@tailwindcss/vite";
import path from "node:path";
import { mergeConfig } from "vite";

const config: StorybookConfig = {
  stories: ["../src/**/*.stories.tsx"],
  addons: ["@storybook/addon-docs", "@storybook/addon-a11y", "@storybook/addon-vitest"],
  framework: "@storybook/react-vite",
  storySorts: async (existing: unknown[] = []) => [
    ...existing,
    {
      method: "alphabetical",
      order: [
        "App",
        [
          "Home",
          ["Page", "Lane panel"],
          "Tasks",
          ["Page", "Board", "List", "Detail", "New task", "Start lane", "Label picker", "Import issues", "Archive and trash"],
          "Repositories",
          ["Page", "Dialogs", ["New lane", "Link task", "Rename lane", "Delete lane", "Import sessions", "Scan folder", "Initialize Git", "Remove repository"]],
          "Repository",
          ["Page", "Lanes", "Lane list", "Tasks", "Overlap", ["Tab", "Pages"], "Usage", "Settings"],
          "Lane",
          [
            "Page",
            "Chat",
            ["Timeline", "Tool cards", "Approval", "Composer", "Model picker", "Permission chip", "Usage limits", "Terminal session", "Outputs", "Output preview"],
            "Changes",
            ["Diff", "Expanded diff", "Highlighted text"],
            "Revision",
            "Git"
          ],
          "Settings",
          ["Page", "General", "Repositories", "Agent defaults", "Agents", "Tools", "Appearance"],
          "Shell",
          ["Rail", "Rail limits meter", "App topbar", "Topbar", "Command menu", "Shortcuts", "Connection screens", "Error boundary", "Toasts", "Layouts", ["Page", "Tabbed page", "Two-pane page", "Tree group"]]
        ],
        "Building blocks",
        [
          "Foundations",
          ["Tokens", "Accent color"],
          "Primitives",
          ["Button", "LinkButton", "Input", "Textarea", "Label", "RadioGroup", "Switch", "Progress", "Badge", "Kbd", "Card", "Collapsible", "Dialog", "Sheet", "Popover", "DropdownMenu", "Tooltip", "*"],
          "Motion",
          ["CrossFade", "Presence", "PageTransition"],
          "Components",
          ["Field", "Form", "Select", "SearchField", "Segmented", "Checkbox", "Chip", "Callout", "Hint", "IconAction", "ConfirmDialog", "CreateDialog", "EmptyState", "StatusDot", "KpiStrip", "SwatchGroup", "*", "Filters", "Icons", "Lanes", "Markdown", "Tasks"]
        ],
        "Mockups"
      ]
    }
  ],
  viteFinal: (viteConfig) =>
    mergeConfig(viteConfig, {
      plugins: [tailwindcss()],
      resolve: { alias: { "@": path.resolve(import.meta.dirname, "../src") } }
    })
};

export default config;
