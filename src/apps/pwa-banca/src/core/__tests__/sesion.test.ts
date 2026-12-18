import { leerRoles, ROLES_BANCARIOS, useSesionStore } from '../sesion';

function codificarBase64Url(valor: object): string {
  const json = JSON.stringify(valor);
  const bytes = new TextEncoder().encode(json);
  let binario = '';
  for (const byte of bytes) {
    binario += String.fromCharCode(byte);
  }
  return btoa(binario).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function crearJwtFalso(payload: Record<string, unknown>): string {
  const header = codificarBase64Url({ alg: 'HS256', typ: 'JWT' });
  const body = codificarBase64Url(payload);
  return `${header}.${body}.firma_falsa`;
}

describe('leerRoles', () => {
  it('extrae el rol cuando el claim role viene como texto simple', () => {
    const token = crearJwtFalso({ sub: '1', role: ROLES_BANCARIOS.Admin });
    expect(leerRoles(token)).toEqual(['ROLE_ADMIN']);
  });

  it('extrae todos los roles cuando el claim role viene como arreglo', () => {
    const token = crearJwtFalso({
      sub: '1',
      role: [ROLES_BANCARIOS.Cajero, ROLES_BANCARIOS.SupervisorCaja],
    });
    expect(leerRoles(token)).toEqual(['ROLE_CAJERO', 'ROLE_SUPERVISOR_CAJA']);
  });

  it('devuelve arreglo vacío ante tokens inválidos o malformados', () => {
    expect(leerRoles('')).toEqual([]);
    expect(leerRoles('token-sin-puntos')).toEqual([]);
    expect(leerRoles('a.!!!no-base64!!!.c')).toEqual([]);
    expect(leerRoles('a.bm9LWl9qc29u.c')).toEqual([]);
  });
});

describe('useSesionStore', () => {
  beforeEach(() => {
    useSesionStore.getState().cerrarSesion();
  });

  it('guarda el token y decodifica los roles al iniciar sesión, y limpia al cerrar sesión', () => {
    const token = crearJwtFalso({ role: ROLES_BANCARIOS.Socio });

    useSesionStore.getState().iniciarSesion(token);
    expect(useSesionStore.getState().token).toBe(token);
    expect(useSesionStore.getState().roles).toEqual(['ROLE_SOCIO']);

    useSesionStore.getState().cerrarSesion();
    expect(useSesionStore.getState().token).toBeNull();
    expect(useSesionStore.getState().roles).toEqual([]);
  });
});
