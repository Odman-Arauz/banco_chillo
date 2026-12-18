import { create } from 'zustand';

export const CLAVE_TOKEN = 'bc_auth_token';

/**
 * Decodifica un payload JWT en base64url sin depender de librerías externas.
 * Funciona tanto en navegador (atob) como en Node/Jest (Buffer).
 */
function decodificarBase64Url(segmento: string): string {
  const normalizado = segmento.replace(/-/g, '+').replace(/_/g, '/');
  const padding = normalizado.length % 4 === 0 ? '' : '='.repeat(4 - (normalizado.length % 4));
  const base64 = normalizado + padding;

  if (typeof globalThis.atob === 'function') {
    return globalThis.atob(base64);
  }
  return Buffer.from(base64, 'base64').toString('utf-8');
}

/**
 * Función pura que extrae los roles desde el claim `role` de un JWT.
 * Soporta texto, arreglo de textos o devuelve [] si el token es inválido.
 */
export function leerRoles(token: string | null | undefined): string[] {
  if (!token || typeof token !== 'string') {
    return [];
  }

  const partes = token.split('.');
  if (partes.length !== 3) {
    return [];
  }

  try {
    const json = decodificarBase64Url(partes[1]);
    const payload = JSON.parse(json) as { role?: unknown };
    const claim = payload?.role;

    if (typeof claim === 'string' && claim.trim() !== '') {
      return [claim.trim()];
    }

    if (Array.isArray(claim)) {
      return claim.filter((r): r is string => typeof r === 'string' && r.trim() !== '');
    }

    return [];
  } catch {
    return [];
  }
}

function leerTokenGuardado(): string | null {
  try {
    if (typeof globalThis.localStorage !== 'undefined') {
      return globalThis.localStorage.getItem(CLAVE_TOKEN);
    }
  } catch {
    // Entorno sin localStorage disponible
  }
  return null;
}

function guardarToken(token: string | null): void {
  try {
    if (typeof globalThis.localStorage !== 'undefined') {
      if (token) {
        globalThis.localStorage.setItem(CLAVE_TOKEN, token);
      } else {
        globalThis.localStorage.removeItem(CLAVE_TOKEN);
      }
    }
  } catch {
    // Entorno sin localStorage disponible
  }
}

export interface EstadoSesion {
  token: string | null;
  roles: string[];
  iniciarSesion: (token: string) => void;
  cerrarSesion: () => void;
}

const tokenInicial = leerTokenGuardado();

export const useSesion = create<EstadoSesion>((set) => ({
  token: tokenInicial,
  roles: leerRoles(tokenInicial),

  iniciarSesion: (token: string) => {
    guardarToken(token);
    set({
      token,
      roles: leerRoles(token),
    });
  },

  cerrarSesion: () => {
    guardarToken(null);
    set({
      token: null,
      roles: [],
    });
  },
}));