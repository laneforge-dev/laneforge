# UI Design

The cross-product design rules live in [`GUIDELINES.md` of `laneforge-dev/laneforge-design`](https://github.com/laneforge-dev/laneforge-design/blob/main/GUIDELINES.md): colour roles, no glows, tokens over hard-coded values, typography, light/dark and palettes, motion, Apple HIG, focus and keyboard, placeholders. Read it first. This file holds only the desktop app rules.

## Design package

- Tokens, palettes, base CSS, the Tailwind v4 mapping and fonts are a tagged `laneforge-design` snapshot in `desktop/ui/src/design/`. Change them upstream, release a tag, then run `rtk sh scripts/sync-design.sh <tag>` (Windows: `rtk pwsh -File scripts/sync-design.ps1 <tag>`) from the repository root; never edit the snapshot directly.
- Layout and component design reference is `docs/mockups/` (`shared/components.css`, `shared/pages.css`). Its `shared/tokens.css` and `shared/themes.css` are frozen snapshots so the mockups open as files.
- Appearance (light/dark, palette, fonts) lives in Settings and is stored per device.

## Components

- Use an existing library before building a component from scratch; name the library in the plan.
- Foundation: shadcn/ui with Radix and Tailwind CSS v4. Add components through the shadcn CLI.
- Customize shadcn with tight radius, brand tokens and project typography; never ship its default appearance.
- Use Sonner for toasts, cmdk for command menus, Vaul for drawers/sheets and Number Flow for changing numbers.
- For agent, streaming, approval and diff UI, verify and use a dedicated AI component library.

## Forms and Settings

- Forms and Settings use one centered column around 720px, grouped cards, section titles, left labels, right controls and equal control heights.
- Settings save on change and confirm with a toast; do not add a Save button.
