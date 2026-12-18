import { apiFetch } from '../../core/api';

export const MENSAJE_CONFLICTO_409 = 'Otra persona modificó este registro';

export interface Agencia {
  id: string;
  codigo: string;
  nombre: string;
  telefono: string;
  direccion: string;
  activa: boolean;
  version?: number;
}

export interface Ventanilla {
  id: string;
  agenciaId: string;
  numero: string;
  cajeroId?: string | null;
  activa: boolean;
}

export interface UsuarioAdmin {
  id: string;
  usuario: string;
  nombreCompleto: string;
  roles: string[];
  bloqueado: boolean;
}

export interface ServicioSalud {
  nombre: string;
  estado: 'OK' | 'DEGRADADO' | 'CAIDO';
  latenciaMs?: number;
}

export function esConflicto409(error: unknown): boolean {
  const msg = error instanceof Error ? error.message : String(error ?? '');
  return msg.includes('409') || msg.toLowerCase().includes('conflict');
}

export async function listarAgencias(): Promise<Agencia[]> {
  return apiFetch<Agencia[]>('/cajeros/agencias');
}

export async function crearAgencia(payload: Omit<Agencia, 'id' | 'activa'>): Promise<Agencia> {
  return apiFetch<Agencia>('/cajeros/agencias', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function actualizarAgencia(
  id: string,
  payload: Partial<Agencia>
): Promise<Agencia> {
  return apiFetch<Agencia>(`/cajeros/agencias/${encodeURIComponent(id)}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function desactivarAgencia(id: string): Promise<void> {
  return apiFetch<void>(`/cajeros/agencias/${encodeURIComponent(id)}`, {
    method: 'DELETE',
  });
}

export async function listarVentanillas(agenciaId?: string): Promise<Ventanilla[]> {
  const qs = agenciaId ? `?agenciaId=${encodeURIComponent(agenciaId)}` : '';
  return apiFetch<Ventanilla[]>(`/cajeros/ventanillas${qs}`);
}

export async function asignarCajeroVentanilla(payload: {
  ventanillaId: string;
  cajeroId: string;
}): Promise<void> {
  return apiFetch<void>('/asignaciones', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function listarUsuarios(): Promise<UsuarioAdmin[]> {
  return apiFetch<UsuarioAdmin[]>('/auth/usuarios');
}

export async function actualizarUsuario(
  id: string,
  payload: Partial<UsuarioAdmin>
): Promise<UsuarioAdmin> {
  return apiFetch<UsuarioAdmin>(`/auth/usuarios/${encodeURIComponent(id)}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function obtenerSaludServicios(): Promise<ServicioSalud[]> {
  return apiFetch<ServicioSalud[]>('/health/servicios');
}

export async function cambiarClavePerfil(payload: {
  claveActual: string;
  claveNueva: string;
}): Promise<void> {
  return apiFetch<void>('/auth/perfil/clave', {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function actualizarPreferenciasNotificacion(payload: {
  correo: boolean;
  sms: boolean;
  enApp: boolean;
}): Promise<void> {
  return apiFetch<void>('/notificaciones/preferencias', {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

/**
 * Borra las cachés del navegador al cerrar sesión (privacidad en PC compartida).
 */
export async function limpiarCachesOffline(): Promise<void> {
  if (typeof globalThis.caches !== 'undefined') {
    const nombres = await globalThis.caches.keys();
    await Promise.all(nombres.map((nombre) => globalThis.caches.delete(nombre)));
  }
}

/**
 * Determina si las operaciones de dinero deben estar deshabilitadas.
 */
export function operacionesDineroHabilitadas(enLinea: boolean): boolean {
  return enLinea;
}