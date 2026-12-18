import React from 'react';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { ROLES_BANCARIOS, useSesionStore } from '../../../core/sesion';
import {
  AperturaCajaScreen,
  calcularTotalCentavos,
  DenominacionDto,
  formatearCentavos,
} from '../AperturaCajaScreen';

function codificarBase64Url(valor: object): string {
  const bytes = new TextEncoder().encode(JSON.stringify(valor));
  let binario = '';
  for (const byte of bytes) {
    binario += String.fromCharCode(byte);
  }
  return btoa(binario).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function crearJwtFalso(role: string): string {
  const header = codificarBase64Url({ alg: 'HS256', typ: 'JWT' });
  const body = codificarBase64Url({ role });
  return `${header}.${body}.firma`;
}

describe('AperturaCajaScreen y cálculo en centavos', () => {
  const fetchOriginal = globalThis.fetch;

  beforeEach(() => {
    useSesionStore.getState().iniciarSesion(crearJwtFalso(ROLES_BANCARIOS.Cajero));
  });

  afterEach(async () => {
    await cleanup();
    globalThis.fetch = fetchOriginal;
    useSesionStore.getState().cerrarSesion();
  });

  it('calcula el total en centavos enteros evitando errores de punto flotante (0.1 + 0.2 = 0.30)', () => {
    const denominaciones: DenominacionDto[] = [
      { id: 1, tipo: 'MONEDA', valor: 0.1 },
      { id: 2, tipo: 'MONEDA', valor: 0.2 },
      { id: 3, tipo: 'BILLETE', valor: 20 },
    ];

    const centavos = calcularTotalCentavos(denominaciones, { 1: 1, 2: 1 });
    expect(centavos).toBe(30);
    expect(formatearCentavos(centavos)).toBe('$0.30');

    const centavosDoscientos = calcularTotalCentavos(denominaciones, { 3: 10 });
    expect(centavosDoscientos).toBe(20000);
    expect(formatearCentavos(centavosDoscientos)).toBe('$200.00');
  });

  it('mantiene deshabilitado el botón con total $0.00 y permite abrir caja con 10 billetes de $20', async () => {
    const denominaciones: DenominacionDto[] = [
      { id: 1, tipo: 'BILLETE', valor: 20 },
      { id: 2, tipo: 'MONEDA', valor: 0.25 },
    ];

    globalThis.fetch = jest.fn(async (url: RequestInfo | URL, init?: RequestInit) => {
      const urlTexto = String(url);
      if (urlTexto.endsWith('/health')) {
        return { ok: true, status: 200, json: async () => ({}) } as Response;
      }
      if (urlTexto.endsWith('/cajeros/sesiones/activa')) {
        return {
          ok: false,
          status: 404,
          json: async () => ({ detail: 'No hay sesión activa.' }),
        } as Response;
      }
      if (urlTexto.endsWith('/cajeros/denominaciones')) {
        return {
          ok: true,
          status: 200,
          json: async () => denominaciones,
        } as Response;
      }
      if (urlTexto.endsWith('/cajeros/sesiones/apertura') && init?.method === 'POST') {
        return {
          ok: true,
          status: 201,
          json: async () => ({
            id: 'sesion-demo-1',
            ventanillaId: 1,
            cajeroId: 'cajero-demo-1',
            fechaApertura: '2026-12-17T15:00:00Z',
            saldoInicial: 200.0,
            estado: 'ABIERTA',
            desglose: [{ id: 1, denominacionId: 1, valorUnitario: 20, cantidad: 10, subtotal: 200 }],
          }),
        } as Response;
      }
      throw new Error(`URL inesperada: ${urlTexto}`);
    }) as typeof fetch;

    await render(<AperturaCajaScreen />);

    await waitFor(
      () => {
        expect(screen.getByTestId('formulario-apertura-caja')).toBeTruthy();
      },
      { timeout: 10000 }
    );

    const botonAbrir = screen.getByTestId('boton-abrir-caja');
    expect(botonAbrir.props.accessibilityState?.disabled).toBe(true);
    expect(screen.getByTestId('total-apertura').props.children).toBe('$0.00');

    await fireEvent.changeText(screen.getByTestId('cantidad-den-1'), '10');
    expect(screen.getByTestId('total-apertura').props.children).toBe('$200.00');
    expect(screen.getByTestId('boton-abrir-caja').props.accessibilityState?.disabled).toBe(false);

    await fireEvent.press(screen.getByTestId('boton-abrir-caja'));
    expect(screen.getByTestId('confirmacion-apertura')).toBeTruthy();

    await fireEvent.press(screen.getByTestId('boton-confirmar-apertura'));

    await waitFor(
      () => {
        expect(screen.getByTestId('resumen-caja-abierta')).toBeTruthy();
        expect(screen.getByText('Caja abierta')).toBeTruthy();
        expect(screen.getByTestId('saldo-inicial-caja')).toBeTruthy();
      },
      { timeout: 10000 }
    );
  }, 30000);
});
