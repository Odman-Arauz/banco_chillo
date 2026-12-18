// ====================================================
// Cliente Base HTTP con ProblemDetails, Renovación JWT e Idempotencia
// ====================================================

import { CLAVE_REFRESH_TOKEN_AUTH, CLAVE_TOKEN_AUTH, useSesionStore } from './sesion';

// Local: http://localhost:5000/api/v1 (gateway). Vercel: variable EXPO_PUBLIC_API_URL con la URL del gateway en Render.
export const API_BASE_URL = process.env.EXPO_PUBLIC_API_URL || 'http://localhost:5000/api/v1';

export class ErrorApi extends Error {
  readonly estado: number;
  readonly mensaje: string;
  readonly errores?: Record<string, string[]>;

  constructor(estado: number, mensaje: string, errores?: Record<string, string[]>) {
    super(mensaje);
    this.name = 'ErrorApi';
    this.estado = estado;
    this.mensaje = mensaje;
    this.errores = errores;
  }
}

export interface OpcionesApiFetch extends RequestInit {
  claveIdempotencia?: string;
  omitirRenovacion?: boolean;
}

interface RespuestaRenovar {
  accessToken: string;
  refreshToken: string;
}

const RUTAS_SIN_RENOVACION = ['/auth/login', '/auth/mfa/verificar', '/auth/renovar'];

let manejadorNoAutorizado: (() => void) | null = null;
let promesaRenovacionActiva: Promise<string | null> | null = null;

export function registrarRedireccionLogin(manejador: (() => void) | null): void {
  manejadorNoAutorizado = manejador;
}

function leerStorageSeguro(clave: string): string | null {
  try {
    if (typeof window !== 'undefined' && typeof window.localStorage !== 'undefined') {
      return window.localStorage.getItem(clave);
    }
  } catch {
    return null;
  }
  return null;
}

function obtenerTokenActual(): string | null {
  return useSesionStore.getState().token || leerStorageSeguro(CLAVE_TOKEN_AUTH);
}

function obtenerRefreshTokenActual(): string | null {
  return useSesionStore.getState().refreshToken || leerStorageSeguro(CLAVE_REFRESH_TOKEN_AUTH);
}

async function construirErrorApi(response: Response): Promise<ErrorApi> {
  const errorData = await response.json().catch(() => ({} as Record<string, unknown>));
  const mensaje =
    (typeof errorData.detail === 'string' && errorData.detail.trim()) ||
    (typeof errorData.title === 'string' && errorData.title.trim()) ||
    (typeof errorData.message === 'string' && errorData.message.trim()) ||
    `Error HTTP ${response.status}`;

  const erroresCrudos = errorData.errores;
  const errores =
    erroresCrudos && typeof erroresCrudos === 'object' && !Array.isArray(erroresCrudos)
      ? (erroresCrudos as Record<string, string[]>)
      : undefined;

  return new ErrorApi(response.status, mensaje, errores);
}

async function renovarSesionCompartida(fetcher: typeof fetch): Promise<string | null> {
  if (promesaRenovacionActiva) {
    return promesaRenovacionActiva;
  }

  const refreshToken = obtenerRefreshTokenActual();
  if (!refreshToken) {
    return null;
  }

  promesaRenovacionActiva = (async () => {
    try {
      const resp = await fetcher(`${API_BASE_URL}/auth/renovar`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
      });

      if (!resp.ok) {
        return null;
      }

      const data = (await resp.json().catch(() => null)) as RespuestaRenovar | null;
      if (!data?.accessToken) {
        return null;
      }

      useSesionStore.getState().iniciarSesion(data.accessToken, data.refreshToken ?? refreshToken);
      return data.accessToken;
    } catch {
      return null;
    }
  })().finally(() => {
    promesaRenovacionActiva = null;
  });

  return promesaRenovacionActiva;
}

export async function apiFetch<T>(
  endpoint: string,
  options: OpcionesApiFetch = {},
  fetcher: typeof fetch = fetch
): Promise<T> {
  const {
    claveIdempotencia,
    omitirRenovacion = false,
    headers: customHeaders,
    ...fetchOptions
  } = options;

  const construirHeaders = (tokenActual: string | null): Record<string, string> => {
    const headers: Record<string, string> = {
      'Content-Type': 'application/json',
      ...((customHeaders as Record<string, string>) || {}),
    };
    if (tokenActual) {
      headers['Authorization'] = `Bearer ${tokenActual}`;
    }
    if (claveIdempotencia) {
      headers['Idempotency-Key'] = claveIdempotencia;
    }
    return headers;
  };

  let response = await fetcher(`${API_BASE_URL}${endpoint}`, {
    ...fetchOptions,
    headers: construirHeaders(obtenerTokenActual()),
  });

  if (response.status === 401) {
    const puedeRenovar =
      !omitirRenovacion && !RUTAS_SIN_RENOVACION.some((ruta) => endpoint.startsWith(ruta));

    if (!puedeRenovar) {
      throw await construirErrorApi(response);
    }

    const nuevoToken = await renovarSesionCompartida(fetcher);
    if (nuevoToken) {
      response = await fetcher(`${API_BASE_URL}${endpoint}`, {
        ...fetchOptions,
        headers: construirHeaders(nuevoToken),
      });
    }

    if (response.status === 401) {
      useSesionStore.getState().cerrarSesion();
      manejadorNoAutorizado?.();
      throw new ErrorApi(401, 'Sesión expirada o no autorizada (401).');
    }
  }

  if (!response.ok) {
    throw await construirErrorApi(response);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}
