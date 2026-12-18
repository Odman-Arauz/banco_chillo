import React, { useCallback, useEffect, useState } from 'react';
import {
  ActivityIndicator,
  ScrollView,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
} from 'react-native';
import { apiFetch } from '../../core/api';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

export interface AgenciaDto {
  id: number;
  codigo: string;
  nombre: string;
  direccion: string;
  telefono: string | null;
  ciudad: string;
  estado: string;
}

interface AdminDashboardScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
  cargarAgencias?: () => Promise<AgenciaDto[]>;
}

const cargarAgenciasPorDefecto = () => apiFetch<AgenciaDto[]>('/cajeros/agencias');

export function AdminDashboardScreen({
  alNavegar,
  cargarAgencias = cargarAgenciasPorDefecto,
}: AdminDashboardScreenProps) {
  const [agencias, setAgencias] = useState<AgenciaDto[]>([]);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const obtenerAgencias = useCallback(async () => {
    setCargando(true);
    setError(null);
    try {
      const lista = await cargarAgencias();
      setAgencias(Array.isArray(lista) ? lista : []);
    } catch (err) {
      const mensaje = err instanceof Error ? err.message : 'Error al consultar las agencias.';
      setError(mensaje);
    } finally {
      setCargando(false);
    }
  }, [cargarAgencias]);

  useEffect(() => {
    let activo = true;
    cargarAgencias()
      .then((lista) => {
        if (activo) {
          setAgencias(Array.isArray(lista) ? lista : []);
          setError(null);
        }
      })
      .catch((err) => {
        if (activo) {
          const mensaje = err instanceof Error ? err.message : 'Error al consultar las agencias.';
          setError(mensaje);
        }
      })
      .finally(() => {
        if (activo) {
          setCargando(false);
        }
      });

    return () => {
      activo = false;
    };
  }, [cargarAgencias]);

  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Administración" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <View style={styles.filaTitulo}>
          <Text accessibilityRole="header" style={styles.titulo}>
            Panel Administrativo de Agencia
          </Text>
          <TouchableOpacity
            style={styles.botonActualizar}
            onPress={obtenerAgencias}
            accessibilityRole="button">
            <Text style={styles.textoActualizar}>Actualizar</Text>
          </TouchableOpacity>
        </View>

        <Text style={styles.subtitulo}>Agencias registradas en el Gateway (/cajeros/agencias)</Text>

        {cargando ? (
          <View style={styles.tarjetaEstado} testID="cargando-agencias">
            <ActivityIndicator color={Colors.primary[500]} />
            <Text style={styles.textoEstado}>Cargando agencias…</Text>
          </View>
        ) : error ? (
          <View style={styles.tarjetaError} testID="error-agencias">
            <Text style={styles.textoError}>{error}</Text>
            <TouchableOpacity
              style={styles.botonReintentar}
              onPress={obtenerAgencias}
              accessibilityRole="button">
              <Text style={styles.textoReintentar}>Reintentar</Text>
            </TouchableOpacity>
          </View>
        ) : agencias.length === 0 ? (
          <View style={styles.tarjetaEstado} testID="sin-agencias">
            <Text style={styles.textoEstado}>No hay agencias registradas.</Text>
          </View>
        ) : (
          <View style={styles.lista} testID="lista-agencias">
            {agencias.map((agencia) => {
              const activa = agencia.estado.toUpperCase() === 'ACTIVA';
              return (
                <View key={agencia.id} style={styles.tarjetaAgencia}>
                  <View style={styles.filaSuperiorAgencia}>
                    <Text style={styles.codigoAgencia}>{agencia.codigo}</Text>
                    <View style={[styles.badge, activa ? styles.badgeActiva : styles.badgeInactiva]}>
                      <Text style={styles.textoBadge}>{agencia.estado}</Text>
                    </View>
                  </View>
                  <Text style={styles.nombreAgencia}>{agencia.nombre}</Text>
                  <Text style={styles.detalleAgencia}>
                    {agencia.ciudad} · {agencia.direccion}
                  </Text>
                  {agencia.telefono ? (
                    <Text style={styles.detalleAgencia}>Tel: {agencia.telefono}</Text>
                  ) : null}
                </View>
              );
            })}
          </View>
        )}
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  pantalla: {
    flex: 1,
    backgroundColor: Colors.background,
  },
  contenido: {
    padding: 24,
    gap: 16,
    maxWidth: 960,
    width: '100%',
    alignSelf: 'center',
  },
  filaTitulo: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 12,
  },
  titulo: {
    fontSize: 22,
    fontWeight: '700',
    color: Colors.primary[900],
  },
  subtitulo: {
    fontSize: 14,
    color: Colors.text.secondary,
  },
  botonActualizar: {
    minHeight: 44,
    paddingHorizontal: 16,
    borderRadius: 12,
    borderWidth: 1.5,
    borderColor: Colors.secondary[500],
    backgroundColor: Colors.surface,
    justifyContent: 'center',
  },
  textoActualizar: {
    color: Colors.secondary[500],
    fontWeight: '600',
    fontSize: 14,
  },
  tarjetaEstado: {
    backgroundColor: Colors.surface,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E2E8F0',
    padding: 24,
    alignItems: 'center',
    gap: 10,
  },
  textoEstado: {
    fontSize: 14,
    color: Colors.text.secondary,
  },
  tarjetaError: {
    backgroundColor: '#FEF2F2',
    borderRadius: 12,
    borderWidth: 1,
    borderColor: Colors.danger,
    padding: 20,
    gap: 12,
  },
  textoError: {
    color: Colors.danger,
    fontSize: 14,
    fontWeight: '600',
  },
  botonReintentar: {
    minHeight: 44,
    alignSelf: 'flex-start',
    paddingHorizontal: 16,
    borderRadius: 12,
    backgroundColor: Colors.danger,
    justifyContent: 'center',
  },
  textoReintentar: {
    color: Colors.text.inverse,
    fontWeight: '600',
    fontSize: 14,
  },
  lista: {
    gap: 12,
  },
  tarjetaAgencia: {
    backgroundColor: Colors.surface,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E2E8F0',
    padding: 18,
    gap: 6,
  },
  filaSuperiorAgencia: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  codigoAgencia: {
    fontSize: 13,
    fontWeight: '700',
    color: Colors.primary[500],
  },
  badge: {
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 9999,
  },
  badgeActiva: {
    backgroundColor: '#D1FAE5',
  },
  badgeInactiva: {
    backgroundColor: '#E2E8F0',
  },
  textoBadge: {
    fontSize: 12,
    fontWeight: '700',
    color: Colors.primary[900],
  },
  nombreAgencia: {
    fontSize: 17,
    fontWeight: '700',
    color: Colors.text.primary,
  },
  detalleAgencia: {
    fontSize: 14,
    color: Colors.text.secondary,
  },
});
