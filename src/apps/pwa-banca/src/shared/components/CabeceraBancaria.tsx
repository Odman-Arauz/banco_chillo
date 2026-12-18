import React, { useEffect, useState } from 'react';
import { StyleSheet, Text, TouchableOpacity, View } from 'react-native';
import { apiFetch } from '../../core/api';
import { EstadoGateway, verificarGateway } from '../../core/salud';
import { useSesionStore } from '../../core/sesion';
import { Colors } from '../design-tokens/colors';

export type RutaCabecera = 'Login' | 'Socio' | 'Cajero' | 'Admin' | 'ActivarMfa';

interface CabeceraBancariaProps {
  tituloSeccion?: string;
  alNavegar?: (ruta: RutaCabecera) => void;
}

const TEXTO_ESTADO: Record<EstadoGateway, string> = {
  verificando: 'Verificando conexión…',
  'en-linea': 'API Gateway en línea',
  'sin-conexion': 'Sin conexión con el Gateway',
};

export function CabeceraBancaria({ tituloSeccion, alNavegar }: CabeceraBancariaProps) {
  const [estadoGateway, setEstadoGateway] = useState<EstadoGateway>('verificando');
  const token = useSesionStore((s) => s.token);
  const refreshToken = useSesionStore((s) => s.refreshToken);
  const roles = useSesionStore((s) => s.roles);
  const cerrarSesion = useSesionStore((s) => s.cerrarSesion);

  const manejarCerrarSesion = async () => {
    if (refreshToken) {
      await apiFetch<void>('/auth/cerrar-sesion', {
        method: 'POST',
        body: JSON.stringify({ refreshToken }),
        omitirRenovacion: true,
      }).catch(() => undefined);
    }
    cerrarSesion();
    alNavegar?.('Login');
  };

  useEffect(() => {
    let activo = true;
    verificarGateway().then((estado) => {
      if (activo) {
        setEstadoGateway(estado);
      }
    });
    return () => {
      activo = false;
    };
  }, []);

  const colorEstado =
    estadoGateway === 'en-linea'
      ? Colors.success
      : estadoGateway === 'sin-conexion'
        ? Colors.danger
        : Colors.warning;

  return (
    <View style={styles.cabecera}>
      <View style={styles.filaSuperior}>
        <View style={styles.marcaBloque}>
          <Text accessibilityRole="header" style={styles.marca}>
            Banco Chillo
          </Text>
          {tituloSeccion ? <Text style={styles.seccion}>{tituloSeccion}</Text> : null}
        </View>

        <View style={styles.estadoContenedor} testID="indicador-gateway">
          <View style={[styles.punto, { backgroundColor: colorEstado }]} />
          <Text style={[styles.estadoTexto, { color: colorEstado }]}>
            {TEXTO_ESTADO[estadoGateway]}
          </Text>
        </View>
      </View>

      {token ? (
        <View style={styles.barraNavegacion}>
          <Text style={styles.rolTexto}>Rol: {roles.join(', ') || 'Sin rol'}</Text>
          <View style={styles.enlaces}>
            {alNavegar ? (
              <>
                <TouchableOpacity
                  style={styles.enlaceBtn}
                  onPress={() => alNavegar('Socio')}
                  accessibilityRole="button">
                  <Text style={styles.enlaceTexto}>Socio</Text>
                </TouchableOpacity>
                <TouchableOpacity
                  style={styles.enlaceBtn}
                  onPress={() => alNavegar('Cajero')}
                  accessibilityRole="button">
                  <Text style={styles.enlaceTexto}>Cajero</Text>
                </TouchableOpacity>
                <TouchableOpacity
                  style={styles.enlaceBtn}
                  onPress={() => alNavegar('Admin')}
                  accessibilityRole="button">
                  <Text style={styles.enlaceTexto}>Admin</Text>
                </TouchableOpacity>
                <TouchableOpacity
                  style={styles.enlaceBtn}
                  onPress={() => alNavegar('ActivarMfa')}
                  accessibilityRole="button">
                  <Text style={styles.enlaceTexto}>MFA</Text>
                </TouchableOpacity>
              </>
            ) : null}

            <TouchableOpacity
              style={styles.salirBtn}
              onPress={manejarCerrarSesion}
              accessibilityRole="button"
              testID="boton-cerrar-sesion">
              <Text style={styles.salirTexto}>Cerrar sesión</Text>
            </TouchableOpacity>
          </View>
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  cabecera: {
    backgroundColor: Colors.primary[700],
    paddingHorizontal: 20,
    paddingVertical: 14,
    gap: 10,
  },
  filaSuperior: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 12,
  },
  marcaBloque: {
    gap: 2,
  },
  marca: {
    fontSize: 20,
    fontWeight: '700',
    color: Colors.text.inverse,
  },
  seccion: {
    fontSize: 13,
    color: '#CBD5E1',
  },
  estadoContenedor: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: 'rgba(255, 255, 255, 0.1)',
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: 9999,
    gap: 8,
  },
  punto: {
    width: 10,
    height: 10,
    borderRadius: 5,
  },
  estadoTexto: {
    fontSize: 12,
    fontWeight: '600',
  },
  barraNavegacion: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 8,
    paddingTop: 8,
    borderTopWidth: 1,
    borderTopColor: 'rgba(255, 255, 255, 0.14)',
  },
  rolTexto: {
    fontSize: 12,
    color: '#E2E8F0',
    fontWeight: '500',
  },
  enlaces: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 8,
  },
  enlaceBtn: {
    minHeight: 44,
    paddingHorizontal: 12,
    justifyContent: 'center',
    borderRadius: 10,
    backgroundColor: 'rgba(255, 255, 255, 0.12)',
  },
  enlaceTexto: {
    color: Colors.text.inverse,
    fontSize: 13,
    fontWeight: '600',
  },
  salirBtn: {
    minHeight: 44,
    paddingHorizontal: 14,
    justifyContent: 'center',
    borderRadius: 10,
    backgroundColor: Colors.danger,
  },
  salirTexto: {
    color: Colors.text.inverse,
    fontSize: 13,
    fontWeight: '600',
  },
});
