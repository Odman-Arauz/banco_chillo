import { apiFetch, ErrorApi, registrarRedireccionLogin } from '../api';
import { ROLES_BANCARIOS, useSesionStore } from '../sesion';

function codificarBase64Url(valor: object): string {
  const bytes = new TextEncoder().encode(JSON.stringify(valor));
  let binario = '';
  for (const byte of bytes) {
    binario += String.fromCharCode(byte);
  }
  return btoa(binario).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function crearJwtFalso(role: string, jti = '1'): string {
  const header = codificarBase64Url({ alg: 'HS256', typ: 'JWT' });
  const body = codificarBase64Url({ role, jti });
  return `${header}.${body}.firma`;
}

describe('apiFetch, ProblemDetails y renovación compartida', () => {
  afterEach(() => {
    registrarRedireccionLogin(null);
    useSesionStore.getState().cerrarSesion();
  });

  it('adjunta Authorization Bearer y Idempotency-Key cuando se especifica claveIdempotencia', async () => {
    const token = crearJwtFalso(ROLES_BANCARIOS.Admin);
    useSesionStore.getState().iniciarSesion(token);

    const fetchFalso = jest.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => [{ id: 1, codigo: 'AG-001' }],
    });

    const resultado = await apiFetch(
      '/cajeros/agencias',
      { claveIdempotencia: 'clave-unica-001' },
      fetchFalso
    );
    expect(resultado).toEqual([{ id: 1, codigo: 'AG-001' }]);
    expect(fetchFalso).toHaveBeenCalledWith(
      expect.stringContaining('/cajeros/agencias'),
      expect.objectContaining({
        headers: expect.objectContaining({
          Authorization: `Bearer ${token}`,
          'Idempotency-Key': 'clave-unica-001',
        }),
      })
    );
  });

  it('lee detail y errores de ProblemDetails y lanza ErrorApi', async () => {
    const fetchFalso = jest.fn().mockResolvedValue({
      ok: false,
      status: 400,
      json: async () => ({
        title: 'Datos inválidos',
        detail: 'Error de validación en los campos enviados.',
        errores: {
          Identificacion: ['La identificación debe tener 10 dígitos.'],
        },
      }),
    });

    await expect(apiFetch('/auth/login', {}, fetchFalso)).rejects.toMatchObject({
      name: 'ErrorApi',
      estado: 400,
      mensaje: 'Error de validación en los campos enviados.',
      errores: {
        Identificacion: ['La identificación debe tener 10 dígitos.'],
      },
    });
  });

  it('devuelve undefined cuando la respuesta es 204 No Content sin llamar a json()', async () => {
    const jsonSpy = jest.fn();
    const fetchFalso = jest.fn().mockResolvedValue({
      ok: true,
      status: 204,
      json: jsonSpy,
    });

    const resultado = await apiFetch<void>('/auth/mfa/confirmar', { method: 'POST' }, fetchFalso);
    expect(resultado).toBeUndefined();
    expect(jsonSpy).not.toHaveBeenCalled();
  });

  it('ante dos 401 simultáneos realiza una única renovación compartida y repite ambas peticiones', async () => {
    const tokenVencido = crearJwtFalso(ROLES_BANCARIOS.Cajero, 'vencido');
    const tokenNuevo = crearJwtFalso(ROLES_BANCARIOS.Cajero, 'nuevo');
    useSesionStore.getState().iniciarSesion(tokenVencido, 'refresh-token-1');

    let llamadasRenovar = 0;
    const fetchFalso = jest.fn(async (url: RequestInfo | URL, init?: RequestInit) => {
      const urlTexto = String(url);
      if (urlTexto.endsWith('/auth/renovar')) {
        llamadasRenovar += 1;
        await new Promise((resolve) => setTimeout(resolve, 15));
        return {
          ok: true,
          status: 200,
          json: async () => ({
            accessToken: tokenNuevo,
            refreshToken: 'refresh-token-2',
            roles: [ROLES_BANCARIOS.Cajero],
          }),
        } as Response;
      }

      const authHeader = (init?.headers as Record<string, string>)?.Authorization;
      if (authHeader === `Bearer ${tokenVencido}`) {
        return {
          ok: false,
          status: 401,
          json: async () => ({ detail: 'Token vencido' }),
        } as Response;
      }

      return {
        ok: true,
        status: 200,
        json: async () => ({ endpoint: urlTexto }),
      } as Response;
    }) as typeof fetch;

    const [res1, res2] = await Promise.all([
      apiFetch<{ endpoint: string }>('/cajeros/denominaciones', {}, fetchFalso),
      apiFetch<{ endpoint: string }>('/cajeros/agencias', {}, fetchFalso),
    ]);

    expect(llamadasRenovar).toBe(1);
    expect(res1.endpoint).toContain('/cajeros/denominaciones');
    expect(res2.endpoint).toContain('/cajeros/agencias');
    expect(useSesionStore.getState().token).toBe(tokenNuevo);
    expect(useSesionStore.getState().refreshToken).toBe('refresh-token-2');
  });

  it('cierra la sesión y redirige a /login cuando la renovación falla', async () => {
    const token = crearJwtFalso(ROLES_BANCARIOS.Socio);
    useSesionStore.getState().iniciarSesion(token, 'refresh-invalido');

    const redirigirLogin = jest.fn();
    registrarRedireccionLogin(redirigirLogin);

    const fetchFalso = jest.fn().mockResolvedValue({
      ok: false,
      status: 401,
      json: async () => ({ detail: 'Token inválido' }),
    });

    await expect(apiFetch('/cuentas/resumen', {}, fetchFalso)).rejects.toBeInstanceOf(ErrorApi);

    expect(useSesionStore.getState().token).toBeNull();
    expect(useSesionStore.getState().refreshToken).toBeNull();
    expect(useSesionStore.getState().roles).toEqual([]);
    expect(redirigirLogin).toHaveBeenCalledTimes(1);
  });
});
