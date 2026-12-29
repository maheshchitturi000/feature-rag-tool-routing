// Production serves the app and both APIs from one origin. The reverse proxy must send
// /api/auth/* to the Authentication service and every other /api/* path to Documents.
export const environment = {
  apiBaseUrl: '/api',
  authApiBaseUrl: '/api',
};
