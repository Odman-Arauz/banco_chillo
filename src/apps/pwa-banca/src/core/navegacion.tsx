import React, { useCallback, useEffect } from 'react';
import {
  createNavigationContainerRef,
  LinkingOptions,
  NavigationContainer,
} from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AdminDashboardScreen } from '../features/admin-portal/AdminDashboardScreen';
import { ActivarMfaScreen } from '../features/auth/ActivarMfaScreen';
import { LoginScreen } from '../features/auth/LoginScreen';
import { VerificarMfaScreen } from '../features/auth/VerificarMfaScreen';
import { PosicionConsolidadaScreen } from '../features/banca-personal/PosicionConsolidadaScreen';
import { AperturaCajaScreen } from '../features/cajero-ventanilla/AperturaCajaScreen';
import { RutaCabecera } from '../shared/components/CabeceraBancaria';
import { registrarRedireccionLogin } from './api';
import { GuardRol } from './GuardRol';
import { ROLES_BANCARIOS, rutaInicialPorRoles, useSesionStore } from './sesion';

export type RutasApp = {
  Login: undefined;
  VerificarMfa: { tokenDesafio: string };
  ActivarMfa: undefined;
  Socio: undefined;
  Cajero: undefined;
  Admin: undefined;
  AdminAgencias: undefined;
};

const Stack = createNativeStackNavigator<RutasApp>();

export const navigationRef = createNavigationContainerRef<RutasApp>();

let rutaPendiente: RutaCabecera | null = null;

export const configuracionLinking: LinkingOptions<RutasApp> = {
  prefixes: [typeof window !== 'undefined' ? window.location.origin : 'https://banco-chillo.local'],
  config: {
    screens: {
      Login: 'login',
      VerificarMfa: 'mfa/verificar',
      ActivarMfa: 'mfa/activar',
      Socio: 'socio',
      Cajero: 'cajero',
      Admin: 'admin',
      AdminAgencias: 'admin/agencias',
    },
  },
};

export function navegarARuta(ruta: RutaCabecera): void {
  if (!navigationRef.isReady()) {
    rutaPendiente = ruta;
    return;
  }
  rutaPendiente = null;
  if (ruta === 'Login') {
    navigationRef.reset({ index: 0, routes: [{ name: 'Login' }] });
    return;
  }
  navigationRef.navigate(ruta);
}

export function NavegadorPrincipal() {
  const roles = useSesionStore((s) => s.roles);
  const rutaInicial = rutaInicialPorRoles(roles);

  const redirigirALogin = useCallback(() => {
    navegarARuta('Login');
  }, []);

  const irAVerificarMfa = useCallback((tokenDesafio: string) => {
    if (navigationRef.isReady()) {
      navigationRef.navigate('VerificarMfa', { tokenDesafio });
    }
  }, []);

  const manejarContenedorListo = useCallback(() => {
    if (rutaPendiente) {
      const destino = rutaPendiente;
      rutaPendiente = null;
      navegarARuta(destino);
    }
  }, []);

  useEffect(() => {
    registrarRedireccionLogin(redirigirALogin);
    return () => {
      registrarRedireccionLogin(null);
    };
  }, [redirigirALogin]);

  return (
    <NavigationContainer
      ref={navigationRef}
      linking={configuracionLinking}
      onReady={manejarContenedorListo}>
      <Stack.Navigator initialRouteName={rutaInicial} screenOptions={{ headerShown: false }}>
        <Stack.Screen name="Login">
          {() => <LoginScreen alNavegar={navegarARuta} alRequerirMfa={irAVerificarMfa} />}
        </Stack.Screen>

        <Stack.Screen name="VerificarMfa">
          {({ route }) => (
            <VerificarMfaScreen
              tokenDesafio={route.params?.tokenDesafio}
              alNavegar={navegarARuta}
              alVolverLogin={redirigirALogin}
            />
          )}
        </Stack.Screen>

        <Stack.Screen name="ActivarMfa">
          {() => (
            <GuardRol
              rolesPermitidos={Object.values(ROLES_BANCARIOS)}
              alRedirigirLogin={redirigirALogin}
              alIrAMiPanel={navegarARuta}>
              <ActivarMfaScreen alNavegar={navegarARuta} />
            </GuardRol>
          )}
        </Stack.Screen>

        <Stack.Screen name="Socio">
          {() => (
            <GuardRol
              rolesPermitidos={[ROLES_BANCARIOS.Socio]}
              alRedirigirLogin={redirigirALogin}
              alIrAMiPanel={navegarARuta}>
              <PosicionConsolidadaScreen alNavegar={navegarARuta} />
            </GuardRol>
          )}
        </Stack.Screen>

        <Stack.Screen name="Cajero">
          {() => (
            <GuardRol
              rolesPermitidos={[ROLES_BANCARIOS.Cajero, ROLES_BANCARIOS.SupervisorCaja]}
              alRedirigirLogin={redirigirALogin}
              alIrAMiPanel={navegarARuta}>
              <AperturaCajaScreen alNavegar={navegarARuta} />
            </GuardRol>
          )}
        </Stack.Screen>

        <Stack.Screen name="Admin">
          {() => (
            <GuardRol
              rolesPermitidos={[ROLES_BANCARIOS.Admin, ROLES_BANCARIOS.SuperAdmin]}
              alRedirigirLogin={redirigirALogin}
              alIrAMiPanel={navegarARuta}>
              <AdminDashboardScreen alNavegar={navegarARuta} />
            </GuardRol>
          )}
        </Stack.Screen>

        <Stack.Screen name="AdminAgencias">
          {() => (
            <GuardRol
              rolesPermitidos={[ROLES_BANCARIOS.Admin, ROLES_BANCARIOS.SuperAdmin]}
              alRedirigirLogin={redirigirALogin}
              alIrAMiPanel={navegarARuta}>
              <AdminDashboardScreen alNavegar={navegarARuta} />
            </GuardRol>
          )}
        </Stack.Screen>
      </Stack.Navigator>
    </NavigationContainer>
  );
}
