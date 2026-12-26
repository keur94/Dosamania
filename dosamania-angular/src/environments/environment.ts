export const environment = {
  production: true,
  /**
   * Optional absolute backend origin (e.g. "http://localhost:5000").
   * Leave empty to use the current browser hostname with apiPort.
   */
  apiOrigin: '',
  /**
   * Default backend port used when apiOrigin is empty.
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
