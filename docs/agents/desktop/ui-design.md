# UI design

Existing views and Storybook are the visual reference. When a rule leaves room, match them.

## Colors

Use a color by its role, never by its hue:

| Role | Tokens | Use for |
|---|---|---|
| Accent | `--accent`, `--accent-soft`, `--accent-ink`, `--on-accent`, `--focus-ring` | Focus, selection and the one main action |
| Warn | `--warn`, `--warn-soft`, `--on-warn` | Errors, conflicts, destructive actions |
| Good | `--good`, `--good-soft` | Healthy, running, successful |
| Info | `--info` | Neutral information, links that are not the main action |
| Neutral | `--bg`, `--surface`, `--surface-raised`, `--surface-soft`, `--text`, `--muted`, `--faint`, `--line`, `--line-strong` | Everything else |

- The accent is neutral by default: `styles/app.css` sets it to the text color. The user can choose a color in Settings, so a view must work with any accent.
- `*-soft` is a background behind the role color. `on-*` is text on a solid fill.
- Never show a state by color alone. Add text, an icon or a shape.

## Tokens

- Use tokens or their Tailwind names for colors, radii, spacing, shadows and fonts. Never write a hex value or font name in a component. Pixel radii are only for parts smaller than the smallest radius token, such as a checkbox. Exceptions: the color swatches in Settings and the Windows close button.
- Tokens are in `src/design/css/tokens.css`, their Tailwind names in `tailwind.css` beside it. `src/styles/app.css` overrides some, such as the accent. Add a missing value there.
- Tailwind runs without preflight, so browser defaults apply.
- `--font-ui` is for interface text. `--font-code` is for paths, ids, commands, code and numbers that line up. Syntax highlighting uses `--syntax-*`.

## Light and dark

Colors are `light-dark()` values, and `<html>` carries `data-resolved-theme`, plus `data-theme` when the user chose a mode instead of following the system. Mode and accent are stored per device.

Check every visible change in light mode, dark mode and a narrow window. The smallest window is 800×500.

## Depth

- Depth comes from surface steps and 1px `--line` borders. Shadows are only for what floats above the page, such as menus and dialogs. Use `--shadow` there.
- No glows, gloss, neon or decorative gradients.

## Components

- The base is shadcn/ui on Radix and Tailwind CSS v4. Add a primitive with the shadcn CLI and adapt it to the tokens; never ship its default look.
- Use the installed libraries: Sonner for toasts, cmdk for the command menu, Vaul for sheets, Number Flow for changing numbers.
- Look in `src/components/` before building a component. A new shared one needs a [story](../testing.md#ui).

### Header actions

- Buttons in a page header are ghost buttons. Use `HeaderAction`, or `HeaderButton` as a menu trigger, and never pass a variant.
- A view has at most one primary header action, shown outlined with `HeaderAction primary`. A split primary button marks its wrapper with `data-header-primary`.
- `e2e/headerActions.spec.ts` enforces this.

### Forms and settings

- One centered column of about 720px with grouped cards: label on the left, control on the right, equal control heights.
- Settings pages save on change and have no Save button. Dialogs submit.

## Motion

- Use the durations and easings in `src/styles/motion.css` and the components in `components/motion/`. State changes are short.
- At most one standout animation per screen, none in forms and settings.
- `prefers-reduced-motion` turns animations off in `base.css`. Never override it.
- `motion.css` sets `view-transition-name: none` on `:root`. Keep it: in WebKit, which the macOS app uses, running animations in a captured shell jump back when a page transition ends.

## Focus and keyboard

- Follow Apple's Human Interface Guidelines for layout, focus and keyboard navigation.
- Every action works with the keyboard in a sensible order. Dialogs trap focus and close on Escape.
- Keep the 1px focus ring in `--focus-ring` from `src/styles/app.css`. Never remove an outline without an equal replacement.
- Controls in a row have the same height, 36px by default.

## Content

- Say it briefly. Follow the names in the [glossary](../glossary.md).
- Placeholders must not look like real data.
