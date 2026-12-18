import React, { useEffect } from 'react';
import { StyleSheet, Text, TouchableOpacity, View } from 'react-native';
import { Colors } from '../shared/design-tokens/colors';
import { rutaInicialPorRoles, useSesionStore } from './sesion';

interface GuardRolProps {
  rolesPermitidos: readonly string[];
  children: React.ReactNode;
  alRedirigirLogin?: () => void;
  alIrAMiPanel?: (ruta: 'Login' | 'Socio' | 'Cajero' | 'Admin') => void;
}

export function GuardRol({
  rolesPermitidos,
  children,
  alRedirigirLogin,
  alIrAMiPanel,
}: GuardRolProps) {
  const token = useSesionStore((s) => s.token);
  const roles = useSesionStore((s) => s.roles);
  const cerrarSesion = useSesionStore((s) => s.cerrarSesion);

  useEffect(() => {
    if (!token) {
      alRedirigirLogin?.();
    }
  }, [token, alRedirigirLogin]);

  if (!token) {
    return (
      <View style={styles.centrado} testID="guard-sin-sesion">
        <Text style={styles.titulo}>Redirigiendo al inicio de sesión…</Text>
      </View>
    );
  }

  const tienePermiso = roles.some((rol) => rolesPermitidos.includes(rol));

  if (!tienePermiso) {
    const panelPropio = rutaInicialPorRoles(roles);

    return (
      <View style={styles.centrado} testID="guard-no-autorizado">
        <View style={styles.tarjeta}>
          <Text accessibilityRole="header" style={styles.tituloError}>
            Acceso no autorizado
          </Text>
          <Text style={styles.descripcion}>
            Tu rol actual ({roles.length > 0 ? roles.join(', ') : 'sin rol'}) no tiene permisos para abrir esta sección.
          </Text>
          <View style={styles.acciones}>
            {alIrAMiPanel && panelPropio !== 'Login' && (
              <TouchableOpacity
                style={styles.botonPrimario}
                onPress={() => alIrAMiPanel(panelPropio)}
                accessibilityRole="button">
                <Text style={styles.textoPrimario}>Ir a mi panel</Text>
              </TouchableOpacity>
            )}
            <TouchableOpacity
              style={styles.botonSecundario}
              onPress={() => {
                cerrarSesion();
                alRedirigirLogin?.();
              }}
              accessibilityRole="button">
              <Text style={styles.textoSecundario}>Volver al login</Text>
            </TouchableOpacity>
          </View>
        </View>
      </View>
    );
  }

  return <>{children}</>;
}

const styles = StyleSheet.create({
  centrado: {
    flex: 1,
    backgroundColor: Colors.background,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
  },
  tarjeta: {
    width: '100%',
    maxWidth: 460,
    backgroundColor: Colors.surface,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E2E8F0',
    padding: 24,
    gap: 12,
  },
  titulo: {
    fontSize: 16,
    color: Colors.text.secondary,
    fontWeight: '600',
  },
  tituloError: {
    fontSize: 22,
    fontWeight: '700',
    color: Colors.danger,
  },
  descripcion: {
    fontSize: 14,
    color: Colors.text.secondary,
    lineHeight: 20,
  },
  acciones: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
    marginTop: 8,
  },
  botonPrimario: {
    minHeight: 44,
    paddingHorizontal: 16,
    paddingVertical: 10,
    borderRadius: 12,
    backgroundColor: Colors.primary[500],
    justifyContent: 'center',
    alignItems: 'center',
  },
  textoPrimario: {
    color: Colors.text.inverse,
    fontWeight: '600',
    fontSize: 14,
  },
  botonSecundario: {
    minHeight: 44,
    paddingHorizontal: 16,
    paddingVertical: 10,
    borderRadius: 12,
    borderWidth: 1.5,
    borderColor: Colors.secondary[500],
    backgroundColor: Colors.surface,
    justifyContent: 'center',
    alignItems: 'center',
  },
  textoSecundario: {
    color: Colors.secondary[500],
    fontWeight: '600',
    fontSize: 14,
  },
});
