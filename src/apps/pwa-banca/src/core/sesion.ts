// ====================================================
// Gestión de Sesión JWT con Zustand — Banco Chillo
// ====================================================

import { create } from 'zustand';

export const CLAVE_TOKEN_AUTH = 'bc_auth_token';
export const CLAVE_REFRESH_TOKEN_AUTH = 'bc_refresh_token';

export const ROLES_BANCARIOS = {
  SuperAdmin: 'ROLE_SUPERADMIN',
  Admin: 'ROLE_ADMIN',
  SupervisorCaja: 'ROLE_SUPERVISOR_CAJA',
  Cajero: 'ROLE_CAJERO',
  OficialCredito: 'ROLE_OFICIAL_CREDITO',
  Socio: 'ROLE_SOCIO',
  Auditor: 'ROLE_AUDITOR',
} as const;

export type RutaDestinoRol = 'Login' | 'Socio' | 'Cajero' | 'Admin';

function decodificarBase64Url(segmento: string): string {
  const base64Normalizado = segmento.replace(/-/g, '+').replace(/_/g, '/');
  const relleno = base64Normalizado.length % 4;
  const base64 = relleno === 0 ? base64Normalizado : base64Normalizado + '='.repeat(4 - relleno);

  if (typeof globalThis.atob === 'function') {
    const binario = globalThis.atob(base64);
    const bytes = Uint8Array.from(binario, (char) => char.charCodeAt(0));
    if (typeof TextDecoder !== 'undefined') {
      return new TextDecoder().decode(bytes);
    }
    return binario;
  }

  throw new Error('No hay decodificador Base64 disponible en este entorno.');
}

/**
 * Función pura que decodifica el payload de un JWT y extrae el claim `role`
 * (ya sea texto simple o arreglo de textos). Devuelve `[]` ante tokens inválidos.
 */
export function leerRoles(token: string): string[] {
  if (!token || typeof token !== 'string') {
    return [];
  }

  const partes = token.trim().split('.');
  if (partes.length !== 3 || !partes[1]) {
    return [];
  }

  try {
    const jsonPayload = decodificarBase64Url(partes[1]);
    const payload = JSON.parse(jsonPayload) as Record<string, unknown>;

    if (!payload || typeof payload !== 'object') {
      return [];
    }

    const claimRol =
      payload.role ??
      payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

    if (typeof claimRol === 'string') {
      const rolLimpio = claimRol.trim();
      return rolLimpio ? [rolLimpio] : [];
    }

    if (Array.isArray(claimRol)) {
      const rolesUnicos = new Set<string>();
      for (const item of claimRol) {
        if (typeof item === 'string' && item.trim()) {
          rolesUnicos.add(item.trim());
        }
      }
      return Array.from(rolesUnicos);
    }

    return [];
  } catch {
    return [];
  }
}

export function rutaInicialPorRoles(roles: readonly string[]): RutaDestinoRol {
  if (roles.includes(ROLES_BANCARIOS.Admin) || roles.includes(ROLES_BANCARIOS.SuperAdmin)) {
    return 'Admin';
  }
  if (roles.includes(ROLES_BANCARIOS.Cajero) || roles.includes(ROLES_BANCARIOS.SupervisorCaja)) {
    return 'Cajero';
  }
  if (roles.includes(ROLES_BANCARIOS.Socio)) {
    return 'Socio';
  }
  return 'Login';
}

function obtenerStorage(): Storage | null {
  try {
    if (typeof window !== 'undefined' && typeof window.localStorage !== 'undefined') {
      return window.localStorage;
    }
  } catch {
    return null;
  }
  return null;
}

function leerValorInicial(clave: string): string | null {
  const storage = obtenerStorage();
  return storage ? storage.getItem(clave) : null;
}

export interface EstadoSesion {
  token: string | null;
  refreshToken: string | null;
  roles: string[];
  iniciarSesion: (accessToken: string, refreshToken?: string | null) => void;
  cerrarSesion: () => void;
  hidratarSesion: () => void;
}

const tokenInicial = leerValorInicial(CLAVE_TOKEN_AUTH);
const refreshTokenInicial = leerValorInicial(CLAVE_REFRESH_TOKEN_AUTH);

export const useSesionStore = create<EstadoSesion>((set) => ({
  token: tokenInicial,
  refreshToken: refreshTokenInicial,
  roles: tokenInicial ? leerRoles(tokenInicial) : [],

  iniciarSesion: (accessToken: string, refreshToken?: string | null) => {
    const storage = obtenerStorage();
    const refreshNormalizado = refreshToken ?? null;
    if (storage) {
      storage.setItem(CLAVE_TOKEN_AUTH, accessToken);
      if (refreshNormalizado) {
        storage.setItem(CLAVE_REFRESH_TOKEN_AUTH, refreshNormalizado);
      } else {
        storage.removeItem(CLAVE_REFRESH_TOKEN_AUTH);
      }
    }
    set({
      token: accessToken,
      refreshToken: refreshNormalizado,
      roles: leerRoles(accessToken),
    });
  },

  cerrarSesion: () => {
    const storage = obtenerStorage();
    if (storage) {
      storage.removeItem(CLAVE_TOKEN_AUTH);
      storage.removeItem(CLAVE_REFRESH_TOKEN_AUTH);
    }
    set({
      token: null,
      refreshToken: null,
      roles: [],
    });
  },

  hidratarSesion: () => {
    const tokenGuardado = leerValorInicial(CLAVE_TOKEN_AUTH);
    const refreshGuardado = leerValorInicial(CLAVE_REFRESH_TOKEN_AUTH);
    set({
      token: tokenGuardado,
      refreshToken: refreshGuardado,
      roles: tokenGuardado ? leerRoles(tokenGuardado) : [],
    });
  },
}));
