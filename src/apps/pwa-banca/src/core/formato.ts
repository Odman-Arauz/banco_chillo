// Formateadores es-EC para moneda (USD), fechas y cálculo consolidado.

const formateadorMoneda = new Intl.NumberFormat('es-EC', {
  style: 'currency',
  currency: 'USD',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

const formateadorFecha = new Intl.DateTimeFormat('es-EC', {
  year: 'numeric',
  month: 'short',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
});

export function formatearMoneda(monto: number): string {
  return formateadorMoneda.format(Number.isFinite(monto) ? monto : 0);
}

export function formatearFecha(fechaIso: string | Date): string {
  const fecha = typeof fechaIso === 'string' ? new Date(fechaIso) : fechaIso;
  if (Number.isNaN(fecha.getTime())) {
    return 'Fecha inválida';
  }
  return formateadorFecha.format(fecha);
}

export function formatearMovimiento(monto: number, tipo: 'CREDITO' | 'DEBITO'): {
  texto: string;
  esCredito: boolean;
} {
  const valorAbs = Math.abs(monto);
  const esCredito = tipo === 'CREDITO';
  return {
    texto: `${esCredito ? '+' : '−'}${formatearMoneda(valorAbs)}`,
    esCredito,
  };
}

export function calcularTotalConsolidado(saldos: Array<{ saldoDisponible: number }>): number {
  const total = saldos.reduce((acc, cuenta) => acc + (Number(cuenta.saldoDisponible) || 0), 0);
  return Math.round(total * 100) / 100;
}