/** Production: the API runs on its own Azure App Service (ADR-013), so calls go to its absolute URL. */
export const environment = {
  production: true,
  apiBaseUrl: 'https://hn-newest-stories-api-3s4ok.azurewebsites.net',
};
