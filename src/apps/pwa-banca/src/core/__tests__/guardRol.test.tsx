import React from 'react';
import { Text } from 'react-native';
import { render, screen } from '@testing-library/react-native';
import { GuardRol } from '../GuardRol';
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

describe('GuardRol', () => {
  beforeEach(() => {
    useSesionStore.getState().cerrarSesion();
  });

  it('redirige a /login cuando no existe sesión activa', async () => {
    const alRedirigirLogin = jest.fn();

    await render(
      <GuardRol rolesPermitidos={[ROLES_BANCARIOS.Admin]} alRedirigirLogin={alRedirigirLogin}>
        <Text>Contenido Admin</Text>
      </GuardRol>
    );

    expect(alRedirigirLogin).toHaveBeenCalledTimes(1);
    expect(screen.queryByText('Contenido Admin')).toBeNull();
  });

  it('muestra "Acceso no autorizado" cuando un ROLE_CAJERO intenta entrar a /admin', async () => {
    useSesionStore.getState().iniciarSesion(crearJwtFalso(ROLES_BANCARIOS.Cajero));

    await render(
      <GuardRol rolesPermitidos={[ROLES_BANCARIOS.Admin, ROLES_BANCARIOS.SuperAdmin]}>
        <Text>Contenido Admin</Text>
      </GuardRol>
    );

    expect(screen.getByText('Acceso no autorizado')).toBeTruthy();
    expect(screen.queryByText('Contenido Admin')).toBeNull();
  }, 30000);

  it('permite ver el contenido cuando el rol coincide', async () => {
    useSesionStore.getState().iniciarSesion(crearJwtFalso(ROLES_BANCARIOS.Admin));

    await render(
      <GuardRol rolesPermitidos={[ROLES_BANCARIOS.Admin, ROLES_BANCARIOS.SuperAdmin]}>
        <Text>Contenido Admin</Text>
      </GuardRol>
    );

    expect(screen.getByText('Contenido Admin')).toBeTruthy();
  });
});
