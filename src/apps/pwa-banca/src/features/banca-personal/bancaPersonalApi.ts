import { apiFetch } from '../../core/api';
import { MENSAJE_ERROR_503 } from '../../core/idempotencia';

export interface CuentaResumen {
  numeroCuenta: string;
  tipoCuenta: string;
  saldoDisponible: number;
  moneda?: string;
}

export interface Movimiento {
  id: string;
  fecha: string;
  descripcion: string;
  tipo: 'CREDITO' | 'DEBITO';
  monto: number;
  referencia?: string;
}

export interface TransferenciaPayload {
  cuentaOrigen: string;
  cuentaDestino: string;
  monto: number;
  descripcion: string;
}

export interface TransferenciaComprobante {
  idOperacion: string;
  fecha: string;
  cuentaOrigen: string;
  cuentaDestino: string;
  monto: number;
  descripcion: string;
  estado: string;
}

export interface NotificacionItem {
  id: string;
  titulo: string;
  mensaje: string;
  fecha: string;
  leida: boolean;
}

export async function obtenerCuentasMias(): Promise<CuentaResumen[]> {
  return apiFetch<CuentaResumen[]>('/cuentas/mias');
}

export async function obtenerMovimientos(
  numeroCuenta: string,
  params: { fechaDesde?: string; fechaHasta?: string; tipo?: string; pagina?: number } = {}
): Promise<Movimiento[]> {
  const query = new URLSearchParams();
  if (params.fechaDesde) query.set('fechaDesde', params.fechaDesde);
  if (params.fechaHasta) query.set('fechaHasta', params.fechaHasta);
  if (params.tipo && params.tipo !== 'TODOS') query.set('tipo', params.tipo);
  if (params.pagina) query.set('pagina', String(params.pagina));
  const qs = query.toString();
  return apiFetch<Movimiento[]>(`/cuentas/${encodeURIComponent(numeroCuenta)}/movimientos${qs ? `?${qs}` : ''}`);
}

export async function ejecutarTransferencia(
  payload: TransferenciaPayload,
  idempotencyKey: string
): Promise<TransferenciaComprobante> {
  try {
    return await apiFetch<TransferenciaComprobante>('/transacciones/transferencias', {
      method: 'POST',
      headers: {
        'Idempotency-Key': idempotencyKey,
      },
      body: JSON.stringify(payload),
    });
  } catch (error) {
    const mensaje = error instanceof Error ? error.message : '';
    if (mensaje.includes('503')) {
      throw new Error(MENSAJE_ERROR_503);
    }
    throw error;
  }
}

export async function obtenerBandejaNotificaciones(): Promise<NotificacionItem[]> {
  return apiFetch<NotificacionItem[]>('/notificaciones/bandeja');
}
