import { apiFetch } from '../../core/api';
import { MENSAJE_ERROR_503 } from '../../core/idempotencia';

export interface CuentaConsulta {
  numeroCuenta: string;
  titular: string;
  estado: string;
}

export interface ResultadoOperacionCaja {
  idOperacion: string;
  tipo: 'DEPOSITO' | 'RETIRO';
  numeroCuenta: string;
  titular: string;
  monto: number;
  fecha: string;
  estado: string;
}

export interface ResumenArqueo {
  idArqueo: string;
  totalContado: number;
  saldoTeorico: number;
  diferencia: number;
  observacion?: string;
  fecha: string;
}

export function requiereDeclaracionFondos(monto: number): boolean {
  return Number.isFinite(monto) && monto > 5000;
}

export function requiereAutorizacionSupervisor(monto: number): boolean {
  return Number.isFinite(monto) && monto >= 2000;
}

export function validarArqueo(
  totalContado: number,
  saldoTeorico: number,
  observacion: string
): { valido: boolean; hayDescuadre: boolean; mensaje?: string } {
  const diferencia = Math.round((totalContado - saldoTeorico) * 100) / 100;
  const hayDescuadre = diferencia !== 0;

  if (hayDescuadre && !observacion.trim()) {
    return {
      valido: false,
      hayDescuadre: true,
      mensaje: 'Existe un descuadre. La observación es obligatoria para cerrar la caja.',
    };
  }
  return { valido: true, hayDescuadre };
}

export async function consultarCuenta(numeroCuenta: string): Promise<CuentaConsulta> {
  return apiFetch<CuentaConsulta>(`/cuentas/${encodeURIComponent(numeroCuenta)}`);
}

export async function registrarDeposito(
  payload: { numeroCuenta: string; monto: number; declaracionFondos?: string },
  idempotencyKey: string
): Promise<ResultadoOperacionCaja> {
  try {
    return await apiFetch<ResultadoOperacionCaja>('/cajeros/depositos', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify(payload),
    });
  } catch (error) {
    const mensaje = error instanceof Error ? error.message : '';
    if (mensaje.includes('503')) throw new Error(MENSAJE_ERROR_503);
    throw error;
  }
}

export async function registrarRetiro(
  payload: { numeroCuenta: string; cedulaTitular: string; monto: number; codigoAutorizacion?: string },
  idempotencyKey: string
): Promise<ResultadoOperacionCaja> {
  try {
    return await apiFetch<ResultadoOperacionCaja>('/cajeros/retiros', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify(payload),
    });
  } catch (error) {
    const mensaje = error instanceof Error ? error.message : '';
    if (mensaje.includes('503')) throw new Error(MENSAJE_ERROR_503);
    throw error;
  }
}

export async function enviarArqueoCierre(payload: {
  conteo: Record<string, number>;
  totalContado: number;
  observacion?: string;
}): Promise<ResumenArqueo> {
  return apiFetch<ResumenArqueo>('/cajeros/arqueo-cierre', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}