# UI mockups

Open `index.html`. It is the catalog for every page and overlay.

- `pages/` contains one independently openable HTML file per screen.
- `shared/tokens.css` and `shared/themes.css` are frozen snapshots of `laneforge-design`, kept so pages open as files. The tagged copy in `desktop/ui/src/design/` is the application snapshot; change tokens upstream and sync a release tag.
- `shared/components.css` owns reusable controls, cards, lists, shell, and overlays.
- `shared/pages.css` owns screen-specific layouts only.
- `shared/components.js` renders the shared navigation rail and small catalog behavior.

`pages/optimization.html` is the first-class optimization view. Costs links to it instead of embedding all optimization detail.

