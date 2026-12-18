import { apiFetch, registrarRedireccionLogin } from '../api';
import { ROLES_BANCARIOS, useSesionStore } from '../sesion';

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

describe('apiFetch e interceptor 401', () => {
  afterEach(() => {
    registrarRedireccionLogin(null);
    useSesionStore.getState().cerrarSesion();
  });

  it('adjunta el header Authorization Bearer cuando existe sesión', async () => {
    const token = crearJwtFalso(ROLES_BANCARIOS.Admin);
    useSesionStore.getState().iniciarSesion(token);

    const fetchFalso = jest.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => [{ id: 1, codigo: 'AG-001' }],
    });

    const resultado = await apiFetch('/cajeros/agencias', {}, fetchFalso);
    expect(resultado).toEqual([{ id: 1, codigo: 'AG-001' }]);
    expect(fetchFalso).toHaveBeenCalledWith(
      expect.stringContaining('/cajeros/agencias'),
      expect.objectContaining({
        headers: expect.objectContaining({
          Authorization: `Bearer ${token}`,
        }),
      })
    );
  });

  it('ante un 401 cierra la sesión y redirige a /login', async () => {
    const token = crearJwtFalso(ROLES_BANCARIOS.Socio);
    useSesionStore.getState().iniciarSesion(token);

    const redirigirLogin = jest.fn();
    registrarRedireccionLogin(redirigirLogin);

    const fetchFalso = jest.fn().mockResolvedValue({
      ok: false,
      status: 401,
      json: async () => ({}),
    });

    await expect(apiFetch('/cuentas/resumen', {}, fetchFalso)).rejects.toThrow(/401/);

    expect(useSesionStore.getState().token).toBeNull();
    expect(useSesionStore.getState().roles).toEqual([]);
    expect(redirigirLogin).toHaveBeenCalledTimes(1);
  });
});
