export const environment = {
  production: false,
  /**
   * Optional absolute backend origin (e.g. "http://localhost:5000").
   * Leave empty ('') for localhost / local LAN using apiPort.
   */
  apiOrigin: '',
  /**
   * Default local backend port used when apiOrigin is empty.
   */
  apiPort: 5000,
  /**
   * REST API route prefix appended to the resolved backend origin.
   */
  apiPath: '/api',
  /**
   * SignalR hub route path appended to the resolved backend origin.
   */
  signalRHubPath: '/hubs/pos'
};
