import React from 'react';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { ROLES_BANCARIOS, useSesionStore } from '../../../core/sesion';
import { LoginScreen } from '../LoginScreen';
import { VerificarMfaScreen } from '../VerificarMfaScreen';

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

describe('LoginScreen y VerificarMfaScreen', () => {
  const fetchOriginal = globalThis.fetch;

  beforeEach(() => {
    useSesionStore.getState().cerrarSesion();
  });

  afterEach(async () => {
    await cleanup();
    globalThis.fetch = fetchOriginal;
    useSesionStore.getState().cerrarSesion();
  });

  it('ejecuta el flujo con MFA cuando POST /auth/login devuelve requiereMfa: true', async () => {
    const tokenFinal = crearJwtFalso(ROLES_BANCARIOS.Socio);
    const alRequerirMfa = jest.fn();
    const alNavegar = jest.fn();

    globalThis.fetch = jest.fn(async (url: RequestInfo | URL) => {
      const urlTexto = String(url);
      if (urlTexto.endsWith('/health')) {
        return { ok: true, status: 200, json: async () => ({}) } as Response;
      }
      if (urlTexto.endsWith('/auth/login')) {
        return {
          ok: true,
          status: 200,
          json: async () => ({
            requiereMfa: true,
            accessToken: null,
            refreshToken: null,
            tokenDesafio: 'test_desafio_mfa',
            roles: [],
          }),
        } as Response;
      }
      if (urlTexto.endsWith('/auth/mfa/verificar')) {
        return {
          ok: true,
          status: 200,
          json: async () => ({
            requiereMfa: false,
            accessToken: tokenFinal,
            refreshToken: 'refresh-socio-1',
            tokenDesafio: null,
            roles: [ROLES_BANCARIOS.Socio],
          }),
        } as Response;
      }
      throw new Error(`URL inesperada: ${urlTexto}`);
    }) as typeof fetch;

    await render(<LoginScreen alRequerirMfa={alRequerirMfa} alNavegar={alNavegar} />);

    await fireEvent.changeText(screen.getByTestId('input-identificacion'), '3000000061');
    await fireEvent.changeText(screen.getByTestId('input-clave'), 'ClaveDemo123');
    await fireEvent.press(screen.getByTestId('boton-iniciar-sesion'));

    await waitFor(
      () => {
        expect(alRequerirMfa).toHaveBeenCalledWith('test_desafio_mfa');
      },
      { timeout: 10000 }
    );

    await cleanup();
    await render(<VerificarMfaScreen tokenDesafio="test_desafio_mfa" alNavegar={alNavegar} />);

    await fireEvent.changeText(screen.getByTestId('input-codigo-mfa'), '123456');
    await fireEvent.press(screen.getByTestId('boton-verificar-mfa'));

    await waitFor(
      () => {
        expect(useSesionStore.getState().token).toBe(tokenFinal);
        expect(useSesionStore.getState().refreshToken).toBe('refresh-socio-1');
        expect(alNavegar).toHaveBeenCalledWith('Socio');
      },
      { timeout: 10000 }
    );
  }, 30000);

  it('muestra el mensaje de cuenta bloqueada (detail) ante HTTP 422', async () => {
    const detalleBloqueo =
      'La cuenta se encuentra bloqueada temporalmente por múltiples intentos fallidos. Intente nuevamente en 15 minutos.';

    globalThis.fetch = jest.fn(async (url: RequestInfo | URL) => {
      const urlTexto = String(url);
      if (urlTexto.endsWith('/health')) {
        return { ok: true, status: 200, json: async () => ({}) } as Response;
      }
      return {
        ok: false,
        status: 422,
        json: async () => ({
          title: 'Regla de negocio incumplida',
          detail: detalleBloqueo,
        }),
      } as Response;
    }) as typeof fetch;

    await render(<LoginScreen />);

    await fireEvent.changeText(screen.getByTestId('input-identificacion'), '3000000046');
    await fireEvent.changeText(screen.getByTestId('input-clave'), 'ClaveDemo123');
    await fireEvent.press(screen.getByTestId('boton-iniciar-sesion'));

    await waitFor(
      () => {
        expect(screen.getByTestId('error-login')).toBeTruthy();
        expect(screen.getByText(detalleBloqueo)).toBeTruthy();
      },
      { timeout: 10000 }
    );
  }, 30000);
});
