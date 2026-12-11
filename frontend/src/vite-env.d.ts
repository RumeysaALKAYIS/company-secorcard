/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** "1" = deterministic mode for screenshots: animations and transitions off. */
  readonly VITE_DETERMINISTIC?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
