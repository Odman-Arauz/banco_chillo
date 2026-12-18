import React from 'react';
import { Platform, Pressable, StyleSheet, Text, View } from 'react-native';
import { formatearFecha, formatearMoneda } from '../../core/formato';
import { ResultadoOperacionCaja } from './cajeroApi';

interface Props {
  operacion: ResultadoOperacionCaja;
  onVolver?: () => void;
}

export function ComprobanteScreen({ operacion, onVolver }: Props) {
  const imprimir = () => {
    if (Platform.OS === 'web' && typeof window !== 'undefined' && typeof window.print === 'function') {
      window.print();
    }
  };

  return (
    <View style={styles.contenedor}>
      <View style={styles.tarjeta}>
        <Text style={styles.titulo}>Banco Chillo · Comprobante</Text>
        <Text style={styles.fila}>Operación: {operacion.idOperacion}</Text>
        <Text style={styles.fila}>Tipo: {operacion.tipo}</Text>
        <Text style={styles.fila}>Cuenta: {operacion.numeroCuenta}</Text>
        <Text style={styles.fila}>Titular: {operacion.titular}</Text>
        <Text style={styles.fila}>Monto: {formatearMoneda(operacion.monto)}</Text>
        <Text style={styles.fila}>Fecha: {formatearFecha(operacion.fecha)}</Text>
        <Text style={styles.fila}>Estado: {operacion.estado}</Text>
      </View>

      <View style={styles.acciones}>
        <Pressable style={styles.botonPrimario} onPress={imprimir}>
          <Text style={styles.textoPrimario}>Imprimir</Text>
        </Pressable>
        {onVolver ? (
          <Pressable style={styles.botonSecundario} onPress={onVolver}>
            <Text style={styles.textoSecundario}>Volver</Text>
          </Pressable>
        ) : null}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  contenedor: { padding: 16, gap: 12 },
  tarjeta: { backgroundColor: '#FFFFFF', borderRadius: 12, padding: 16, gap: 8, borderWidth: 1, borderColor: '#CBD5E1' },
  titulo: { fontSize: 18, fontWeight: '700', color: '#0F172A', marginBottom: 4 },
  fila: { fontSize: 15, color: '#1E293B' },
  acciones: { flexDirection: 'row', gap: 10 },
  botonPrimario: { backgroundColor: '#0F766E', padding: 12, borderRadius: 8, flex: 1, alignItems: 'center' },
  textoPrimario: { color: '#FFFFFF', fontWeight: '600' },
  botonSecundario: { backgroundColor: '#E2E8F0', padding: 12, borderRadius: 8, flex: 1, alignItems: 'center' },
  textoSecundario: { color: '#0F172A', fontWeight: '600' },
});