declare global {
  interface Window {
    __OTELDEMO_CONFIG__?: {
      apiBaseUrl?: string;
      environment?: string;
    };
  }
}

export const environment = {
  production: false,
  apiBaseUrl: globalThis.window?.__OTELDEMO_CONFIG__?.apiBaseUrl ?? ''
};
