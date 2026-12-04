/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_HOST_PORT?: string;
  readonly VITE_HOST_TOKEN?: string;
}

declare module "monaco-editor/basic-languages/monaco.contribution";
