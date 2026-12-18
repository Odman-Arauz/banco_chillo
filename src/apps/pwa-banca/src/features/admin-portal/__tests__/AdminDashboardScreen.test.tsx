import React from 'react';
import { cleanup, render, screen, waitFor } from '@testing-library/react-native';
import { ROLES_BANCARIOS, useSesionStore } from '../../../core/sesion';
import { AdminDashboardScreen, AgenciaDto } from '../AdminDashboardScreen';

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

describe('AdminDashboardScreen', () => {
  const fetchOriginal = globalThis.fetch;

  beforeEach(() => {
    useSesionStore.getState().iniciarSesion(crearJwtFalso(ROLES_BANCARIOS.Admin));
  });

  afterEach(async () => {
    await cleanup();
    globalThis.fetch = fetchOriginal;
    useSesionStore.getState().cerrarSesion();
  });

  it('renderiza la lista de agencias obtenidas con fetch simulado', async () => {
    const agenciasPrueba: AgenciaDto[] = [
      {
        id: 1,
        codigo: 'AG-001',
        nombre: 'Agencia Matriz El Chillo',
        direccion: 'Av. General Rumiñahui 100',
        telefono: '022330001',
        ciudad: 'Sangolquí',
        estado: 'ACTIVA',
      },
      {
        id: 2,
        codigo: 'AG-002',
        nombre: 'Agencia Valle Norte',
        direccion: 'Calle Principal 205',
        telefono: '022330002',
        ciudad: 'Quito',
        estado: 'ACTIVA',
      },
    ];

    globalThis.fetch = jest.fn(async (url: RequestInfo | URL) => {
      const urlTexto = String(url);
      if (urlTexto.endsWith('/health')) {
        return { ok: true, status: 200, json: async () => ({}) } as Response;
      }
      return {
        ok: true,
        status: 200,
        json: async () => agenciasPrueba,
      } as Response;
    }) as typeof fetch;

    await render(<AdminDashboardScreen />);

    await waitFor(
      () => {
        expect(screen.getByText('API Gateway en línea')).toBeTruthy();
        expect(screen.getByText('AG-001')).toBeTruthy();
        expect(screen.getByText('Agencia Matriz El Chillo')).toBeTruthy();
        expect(screen.getByText('AG-002')).toBeTruthy();
        expect(screen.getByText('Agencia Valle Norte')).toBeTruthy();
      },
      { timeout: 15000 }
    );
  }, 30000);
});
