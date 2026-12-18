import React from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

interface PosicionConsolidadaScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
}

export function PosicionConsolidadaScreen({ alNavegar }: PosicionConsolidadaScreenProps) {
  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Banca Personal" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <Text accessibilityRole="header" style={styles.titulo}>
          Banca Personal — Posición Consolidada
        </Text>

        <View style={styles.tarjeta}>
          <Text style={styles.etiquetaCuenta}>Cuenta de Ahorros · Socio Demo</Text>
          <Text style={styles.numeroCuenta}>Cuenta ****1234</Text>
          <Text style={styles.saldo}>$1,250.00 USD</Text>
          <Text style={styles.estado}>Estado: Activa · Disponible para transferencias</Text>
        </View>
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
    maxWidth: 840,
    width: '100%',
    alignSelf: 'center',
  },
  titulo: {
    fontSize: 22,
    fontWeight: '700',
    color: Colors.primary[900],
  },
  tarjeta: {
    backgroundColor: Colors.surface,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E2E8F0',
    padding: 24,
    gap: 8,
  },
  etiquetaCuenta: {
    fontSize: 14,
    color: Colors.text.secondary,
    fontWeight: '600',
  },
  numeroCuenta: {
    fontSize: 16,
    color: Colors.text.primary,
    fontWeight: '600',
  },
  saldo: {
    fontSize: 28,
    fontWeight: '700',
    color: Colors.primary[500],
    marginVertical: 4,
  },
  estado: {
    fontSize: 13,
    color: Colors.success,
    fontWeight: '600',
  },
});
