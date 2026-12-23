import { mergeConfig } from "vite";
import base from "./vite.config.ts";

export default mergeConfig(base, {
  resolve: {
    alias: [{ find: /^react-dom\/client$/, replacement: "react-dom/profiling" }]
  },
  build: {
    outDir: "dist-bench",
    minify: false,
    emptyOutDir: true
  }
});
