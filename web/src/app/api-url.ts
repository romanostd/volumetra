/** Trocado no build (`define` no angular.json). Vazio quando a API atende na mesma origem. */
declare const API_BASE_URL: string;

export function apiUrl(path: `/api/${string}`): string {
  return API_BASE_URL + path;
}
