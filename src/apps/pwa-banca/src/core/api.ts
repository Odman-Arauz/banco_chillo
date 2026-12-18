// ====================================================
// Cliente Base HTTP con Manejo de JWT, 401 e Idempotencia
// ====================================================

import { CLAVE_TOKEN_AUTH, useSesionStore } from './sesion';

// Local: http://localhost:5000/api/v1 (gateway). Vercel: variable EXPO_PUBLIC_API_URL con la URL del gateway en Render.
export const API_BASE_URL = process.env.EXPO_PUBLIC_API_URL || 'http://localhost:5000/api/v1';

let manejadorNoAutorizado: (() => void) | null = null;

export function registrarRedireccionLogin(manejador: (() => void) | null): void {
  manejadorNoAutorizado = manejador;
}

function obtenerTokenActual(): string | null {
  const tokenEnStore = useSesionStore.getState().token;
  if (tokenEnStore) {
    return tokenEnStore;
  }
  if (typeof window !== 'undefined' && typeof window.localStorage !== 'undefined') {
    return window.localStorage.getItem(CLAVE_TOKEN_AUTH);
  }
  return null;
}

export async function apiFetch<T>(
  endpoint: string,
  options: RequestInit = {},
  fetcher: typeof fetch = fetch
): Promise<T> {
  const token = obtenerTokenActual();

  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...((options.headers as Record<string, string>) || {}),
  };

  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const response = await fetcher(`${API_BASE_URL}${endpoint}`, {
    ...options,
    headers,
  });

  if (response.status === 401) {
    useSesionStore.getState().cerrarSesion();
    manejadorNoAutorizado?.();
    throw new Error('Sesión expirada o no autorizada (401).');
  }

  if (!response.ok) {
    const errorData = await response.json().catch(() => ({} as Record<string, unknown>));
    const mensaje =
      (typeof errorData.detail === 'string' && errorData.detail) ||
      (typeof errorData.message === 'string' && errorData.message) ||
      (typeof errorData.title === 'string' && errorData.title) ||
      `Error HTTP ${response.status}`;
    throw new Error(mensaje);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}
