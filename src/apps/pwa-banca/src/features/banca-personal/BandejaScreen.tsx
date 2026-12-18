import React, { useEffect, useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { formatearFecha } from '../../core/formato';
import { NotificacionItem, obtenerBandejaNotificaciones } from './bancaPersonalApi';

export function BandejaScreen() {
  const [items, setItems] = useState<NotificacionItem[]>([]);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const cargar = async () => {
    setCargando(true);
    setError(null);
    try {
      setItems(await obtenerBandejaNotificaciones());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No se pudo cargar la bandeja.');
    } finally {
      setCargando(false);
    }
  };

  useEffect(() => {
    let activo = true;
    obtenerBandejaNotificaciones()
      .then((data) => {
        if (activo) {
          setItems(data);
          setError(null);
        }
      })
      .catch((err) => {
        if (activo) {
          setError(err instanceof Error ? err.message : 'No se pudo cargar la bandeja.');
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
  }, []);

  return (
    <ScrollView contentContainerStyle={styles.contenedor}>
      <Text style={styles.titulo}>Notificaciones</Text>

      {cargando ? <ActivityIndicator size="large" /> : null}

      {error ? (
        <View style={styles.errorBox}>
          <Text style={styles.errorText}>{error}</Text>
          <Pressable style={styles.boton} onPress={cargar}>
            <Text style={styles.botonTexto}>Reintentar</Text>
          </Pressable>
        </View>
      ) : null}

      {!cargando && !error && items.length === 0 ? (
        <Text style={styles.vacio}>No tienes notificaciones pendientes.</Text>
      ) : null}

      {items.map((item) => (
        <View key={item.id} style={[styles.tarjeta, !item.leida && styles.noLeida]}>
          <Text style={styles.itemTitulo}>{item.titulo}</Text>
          <Text style={styles.itemMensaje}>{item.mensaje}</Text>
          <Text style={styles.itemFecha}>{formatearFecha(item.fecha)}</Text>
        </View>
      ))}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  contenedor: { padding: 16, gap: 10 },
  titulo: { fontSize: 22, fontWeight: '700', color: '#0F172A' },
  tarjeta: { backgroundColor: '#FFFFFF', borderRadius: 10, padding: 12, borderWidth: 1, borderColor: '#E2E8F0', gap: 4 },
  noLeida: { borderColor: '#0F766E', borderWidth: 2 },
  itemTitulo: { fontSize: 15, fontWeight: '700', color: '#0F172A' },
  itemMensaje: { fontSize: 14, color: '#334155' },
  itemFecha: { fontSize: 12, color: '#64748B' },
  vacio: { textAlign: 'center', color: '#64748B', paddingVertical: 20 },
  errorBox: { backgroundColor: '#FEE2E2', padding: 12, borderRadius: 8, gap: 8 },
  errorText: { color: '#991B1B' },
  boton: { backgroundColor: '#0F766E', padding: 10, borderRadius: 8, alignItems: 'center' },
  botonTexto: { color: '#FFFFFF', fontWeight: '600' },
});