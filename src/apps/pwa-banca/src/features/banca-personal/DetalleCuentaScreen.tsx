import React, { useEffect, useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { formatearFecha, formatearMovimiento } from '../../core/formato';
import { Movimiento, obtenerMovimientos } from './bancaPersonalApi';

interface Props {
  numeroCuenta: string;
}

export function DetalleCuentaScreen({ numeroCuenta }: Props) {
  const [movimientos, setMovimientos] = useState<Movimiento[]>([]);
  const [tipo, setTipo] = useState<'TODOS' | 'CREDITO' | 'DEBITO'>('TODOS');
  const [pagina, setPagina] = useState(1);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const cargar = async (paginaDestino: number, reemplazar: boolean) => {
    setCargando(true);
    setError(null);
    try {
      const nuevos = await obtenerMovimientos(numeroCuenta, { tipo, pagina: paginaDestino });
      setMovimientos((prev) => (reemplazar ? nuevos : [...prev, ...nuevos]));
      setPagina(paginaDestino);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No se pudieron cargar los movimientos.');
    } finally {
      setCargando(false);
    }
  };

  useEffect(() => {
    let activo = true;
    obtenerMovimientos(numeroCuenta, { tipo, pagina: 1 })
      .then((nuevos) => {
        if (activo) {
          setMovimientos(nuevos);
          setPagina(1);
          setError(null);
        }
      })
      .catch((err) => {
        if (activo) {
          setError(err instanceof Error ? err.message : 'No se pudieron cargar los movimientos.');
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
  }, [numeroCuenta, tipo]);

  return (
    <ScrollView contentContainerStyle={styles.contenedor}>
      <Text style={styles.titulo}>Movimientos · {numeroCuenta}</Text>

      <View style={styles.filtros}>
        {(['TODOS', 'CREDITO', 'DEBITO'] as const).map((opcion) => (
          <Pressable
            key={opcion}
            style={[styles.chip, tipo === opcion && styles.chipActivo]}
            onPress={() => setTipo(opcion)}
          >
            <Text style={[styles.chipTexto, tipo === opcion && styles.chipTextoActivo]}>{opcion}</Text>
          </Pressable>
        ))}
      </View>

      {error ? (
        <View style={styles.estado}>
          <Text style={styles.textoError}>{error}</Text>
          <Pressable style={styles.boton} onPress={() => cargar(1, true)}>
            <Text style={styles.textoBoton}>Reintentar</Text>
          </Pressable>
        </View>
      ) : null}

      {cargando && movimientos.length === 0 ? <ActivityIndicator size="large" /> : null}

      {!cargando && !error && movimientos.length === 0 ? (
        <Text style={styles.vacio}>No hay movimientos para este filtro.</Text>
      ) : null}

      {movimientos.map((mov) => {
        const formato = formatearMovimiento(mov.monto, mov.tipo);
        return (
          <View key={mov.id} style={styles.item}>
            <View style={{ flex: 1 }}>
              <Text style={styles.descripcion}>{mov.descripcion}</Text>
              <Text style={styles.fecha}>{formatearFecha(mov.fecha)}</Text>
            </View>
            <Text style={[styles.monto, formato.esCredito ? styles.credito : styles.debito]}>
              {formato.texto}
            </Text>
          </View>
        );
      })}

      {movimientos.length > 0 && !cargando ? (
        <Pressable style={styles.boton} onPress={() => cargar(pagina + 1, false)}>
          <Text style={styles.textoBoton}>Cargar más</Text>
        </Pressable>
      ) : null}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  contenedor: { padding: 16, gap: 10 },
  titulo: { fontSize: 20, fontWeight: '700', color: '#0F172A' },
  filtros: { flexDirection: 'row', gap: 8 },
  chip: { paddingVertical: 6, paddingHorizontal: 12, borderRadius: 999, backgroundColor: '#E2E8F0' },
  chipActivo: { backgroundColor: '#0F766E' },
  chipTexto: { fontSize: 13, color: '#0F172A', fontWeight: '600' },
  chipTextoActivo: { color: '#FFFFFF' },
  item: { flexDirection: 'row', alignItems: 'center', backgroundColor: '#FFFFFF', padding: 12, borderRadius: 10, borderWidth: 1, borderColor: '#E2E8F0' },
  descripcion: { fontSize: 15, fontWeight: '600', color: '#1E293B' },
  fecha: { fontSize: 12, color: '#64748B' },
  monto: { fontSize: 15, fontWeight: '700' },
  credito: { color: '#15803D' },
  debito: { color: '#B91C1C' },
  vacio: { textAlign: 'center', color: '#64748B', paddingVertical: 20 },
  estado: { padding: 12, backgroundColor: '#FEE2E2', borderRadius: 8, gap: 8 },
  textoError: { color: '#991B1B' },
  boton: { backgroundColor: '#0F766E', padding: 12, borderRadius: 8, alignItems: 'center' },
  textoBoton: { color: '#FFFFFF', fontWeight: '600' },
});