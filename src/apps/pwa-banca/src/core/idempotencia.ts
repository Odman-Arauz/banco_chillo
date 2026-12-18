export function generarIdempotencyKey(): string {
  if (typeof globalThis.crypto !== 'undefined' && typeof globalThis.crypto.randomUUID === 'function') {
    return globalThis.crypto.randomUUID();
  }
  // Fallback seguro para entornos antiguos de prueba
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    const v = c === 'x' ? r : (r & 0x3) | 0x8;
    return v.toString(16);
  });
}

export const MENSAJE_ERROR_503 =
  'No pudimos confirmar la operación. Reintenta: no se cobrará dos veces';

/**
 * Mantiene la misma clave mientras el payload (ej. cuenta, destino, monto) no cambie.
 * Si el usuario edita los datos, genera una clave nueva.
 */
export function resolverClaveIdempotencia(
  estadoActual: { firmaDatos: string; clave: string } | null,
  firmaNueva: string,
  generador: () => string = generarIdempotencyKey
): { firmaDatos: string; clave: string } {
  if (estadoActual && estadoActual.firmaDatos === firmaNueva) {
    return estadoActual;
  }
  return {
    firmaDatos: firmaNueva,
    clave: generador(),
  };
}