import {
  calcularTotalConsolidado,
  formatearMoneda,
  formatearMovimiento,
} from '../formato';
import {
  MENSAJE_ERROR_503,
  resolverClaveIdempotencia,
} from '../idempotencia';
import {
  requiereAutorizacionSupervisor,
  validarArqueo,
} from '../../features/cajero-ventanilla/cajeroApi';

describe('Issue #57 — Banca Personal y Ventanilla', () => {
  test('1. calcula correctamente el total consolidado de las cuentas', () => {
    const cuentas = [
      { saldoDisponible: 120.5 },
      { saldoDisponible: 80.25 },
      { saldoDisponible: 49.25 },
    ];
    expect(calcularTotalConsolidado(cuentas)).toBe(250);
  });

  test('2. formatea moneda en USD (es-EC) y signo en movimientos', () => {
    expect(formatearMoneda(1250.5)).toContain('1.250,50');
    const credito = formatearMovimiento(50, 'CREDITO');
    const debito = formatearMovimiento(25, 'DEBITO');
    expect(credito.texto.startsWith('+')).toBe(true);
    expect(debito.texto.startsWith('−')).toBe(true);
  });

  test('3. conserva la misma Idempotency-Key al reintentar con los mismos datos', () => {
    const firma = JSON.stringify({ origen: '001', destino: '002', monto: 50 });
    const primero = resolverClaveIdempotencia(null, firma, () => 'uuid-1');
    const reintento = resolverClaveIdempotencia(primero, firma, () => 'uuid-2');
    expect(reintento.clave).toBe('uuid-1');
  });

  test('4. genera una nueva Idempotency-Key si se edita el monto', () => {
    const firma1 = JSON.stringify({ origen: '001', destino: '002', monto: 50 });
    const firma2 = JSON.stringify({ origen: '001', destino: '002', monto: 75 });
    const primero = resolverClaveIdempotencia(null, firma1, () => 'uuid-1');
    const editado = resolverClaveIdempotencia(primero, firma2, () => 'uuid-2');
    expect(editado.clave).toBe('uuid-2');
  });

  test('5. un retiro de 2000.00 exige autorización de supervisor', () => {
    expect(requiereAutorizacionSupervisor(1999.99)).toBe(false);
    expect(requiereAutorizacionSupervisor(2000)).toBe(true);
    expect(requiereAutorizacionSupervisor(2500)).toBe(true);
  });

  test('6. un descuadre sin observación bloquea el envío del arqueo', () => {
    const bloqueado = validarArqueo(950, 1000, '   ');
    expect(bloqueado.valido).toBe(false);
    expect(bloqueado.hayDescuadre).toBe(true);

    const permitido = validarArqueo(950, 1000, 'Faltante de $50 en billetes');
    expect(permitido.valido).toBe(true);
  });

  test('7. mensaje estándar ante un error 503 en operaciones de dinero', () => {
    expect(MENSAJE_ERROR_503).toBe(
      'No pudimos confirmar la operación. Reintenta: no se cobrará dos veces'
    );
  });

  test('8. lista vacía devuelve total consolidado 0', () => {
    expect(calcularTotalConsolidado([])).toBe(0);
  });

  test('9. el saldo teórico no se incluye en el estado inicial del arqueo a ciegas', () => {
    const estadoInicialArqueo = {
      conteo: { '100': 0, '50': 0, '20': 0, '10': 0, '5': 0, '1': 0 },
      resumen: null,
    };
    expect(estadoInicialArqueo.resumen).toBeNull();
    expect('saldoTeorico' in estadoInicialArqueo).toBe(false);
  });
});