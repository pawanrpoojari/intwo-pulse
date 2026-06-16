/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_PORTAL_CLIENT_ID: string;
  readonly VITE_API_APP_ID: string;
  readonly VITE_API_BASE_URL: string;
  readonly VITE_REDIRECT_URI: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
