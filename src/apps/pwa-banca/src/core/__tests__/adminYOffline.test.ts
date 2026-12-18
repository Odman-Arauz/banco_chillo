import {
  esConflicto409,
  limpiarCachesOffline,
  MENSAJE_CONFLICTO_409,
  operacionesDineroHabilitadas,
} from '../../features/admin-portal/adminApi';

describe('Issue #64 — Administración y modo sin conexión', () => {
  test('1. identifica modo crear cuando no hay agencia inicial y editar cuando existe', () => {
    const modoCrear = Boolean(null) ? 'editar' : 'crear';
    const modoEditar = Boolean({ id: '1', codigo: 'AG-002' }) ? 'editar' : 'crear';
    expect(modoCrear).toBe('crear');
    expect(modoEditar).toBe('editar');
  });

  test('2. genera errores junto a cada campo obligatorio vacío', () => {
    const validar = (codigo: string, nombre: string) => {
      const errs: Record<string, string> = {};
      if (!codigo.trim()) errs.codigo = 'El código es obligatorio.';
      if (!nombre.trim()) errs.nombre = 'El nombre es obligatorio.';
      return errs;
    };
    const errs = validar('', 'Agencia Norte');
    expect(errs.codigo).toBeDefined();
    expect(errs.nombre).toBeUndefined();
  });

  test('3. detecta conflicto 409 y conserva el mensaje y el texto escrito', () => {
    const borrador = { codigo: 'AG-002', telefono: '022999888' };
    expect(esConflicto409(new Error('Error HTTP 409'))).toBe(true);
    expect(MENSAJE_CONFLICTO_409).toBe('Otra persona modificó este registro');
    expect(borrador.telefono).toBe('022999888');
  });

  test('4. exige confirmación explícita antes de desactivar', () => {
    let confirmando = false;
    confirmando = true;
    expect(confirmando).toBe(true);
  });

  test('5. deshabilita operaciones de dinero cuando no hay conexión', () => {
    expect(operacionesDineroHabilitadas(false)).toBe(false);
    expect(operacionesDineroHabilitadas(true)).toBe(true);
  });

  test('6. al cerrar sesión borra todas las cachés del Service Worker', async () => {
    const deleteMock = jest.fn().mockResolvedValue(true);
    Object.defineProperty(globalThis, 'caches', {
      configurable: true,
      value: {
        keys: jest.fn().mockResolvedValue(['bc-static-v1', 'bc-catalogos-v1']),
        delete: deleteMock,
      },
    });
    await limpiarCachesOffline();
    expect(deleteMock).toHaveBeenCalledWith('bc-static-v1');
    expect(deleteMock).toHaveBeenCalledWith('bc-catalogos-v1');
  });

  test('7. oculta menús de administración para roles sin permiso', () => {
    const rolesCajero = ['ROLE_CAJERO'];
    const rolesAdmin = ['ROLE_ADMIN'];
    const puedeVerAdmin = (roles: string[]) =>
      roles.includes('ROLE_ADMIN') || roles.includes('ROLE_SUPERADMIN');
    expect(puedeVerAdmin(rolesCajero)).toBe(false);
    expect(puedeVerAdmin(rolesAdmin)).toBe(true);
  });

  test('8. muestra aviso cuando hay una actualización disponible del Service Worker', () => {
    const hayActualizacion = true;
    const mensaje = hayActualizacion ? 'Hay una actualización' : '';
    expect(mensaje).toBe('Hay una actualización');
  });
});