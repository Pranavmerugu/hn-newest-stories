/**
 * Production: the API runs on a separate Azure App Service (ADR-013).
 * The deploy workflow sets the real URL; '' keeps a local production build working behind the dev proxy.
 */
export const environment = {
  production: true,
  apiBaseUrl: '',
};
