import { environment } from '../../environments/environment';

/**
 * Resolves the backend server origin from Angular environment configuration.
 * Uses `environment.apiOrigin` when set; otherwise falls back to HTTP with the
 * current browser hostname (or `localhost` outside a browser) and `environment.apiPort`.
 *
 * @returns Normalized backend origin without a trailing slash (e.g. "http://localhost:5000").
 */
export function getBackendOrigin(): string {
  const configuredOrigin = environment.apiOrigin.trim().replace(/\/+$/, '');
  if (configuredOrigin) {
    return configuredOrigin;
  }

  const hostname =
    typeof window !== 'undefined' && window.location?.hostname
      ? window.location.hostname
      : 'localhost';

  return `http://${hostname}:${environment.apiPort}`;
}

/**
 * Combines the resolved backend origin with a configured route path.
 *
 * @param routePath Route prefix or hub path (with or without a leading slash).
 * @returns Full URL without a trailing slash.
 */
function buildBackendUrl(routePath: string): string {
  const normalizedPath = routePath.startsWith('/') ? routePath : `/${routePath}`;
  return `${getBackendOrigin()}${normalizedPath.replace(/\/+$/, '')}`;
}

/**
 * Builds the base URL for all REST API requests.
 *
 * @returns Full API base URL without a trailing slash (e.g. "http://localhost:5000/api").
 */
export function getApiBaseUrl(): string {
  return buildBackendUrl(environment.apiPath);
}

/**
 * Builds the URL for the SignalR POS realtime hub.
 *
 * @returns Full SignalR hub URL (e.g. "http://localhost:5000/hubs/pos").
 */
export function getSignalRHubUrl(): string {
  return buildBackendUrl(environment.signalRHubPath);
}
