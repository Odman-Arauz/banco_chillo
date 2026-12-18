import React, { useEffect, useState } from 'react';
import { ScrollView, StyleSheet, Text, TouchableOpacity, View } from 'react-native';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

interface AperturaCajaScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
}

const MENSAJES_ATAJO: Record<'F2' | 'F3' | 'F9', string> = {
  F2: 'Atajo F2: Depósito en ventanilla estará disponible en la Semana 6.',
  F3: 'Atajo F3: Retiro en ventanilla estará disponible en la Semana 6.',
  F9: 'Atajo F9: Consulta de estado y saldo de caja estará disponible en la Semana 6.',
};

export function AperturaCajaScreen({ alNavegar }: AperturaCajaScreenProps) {
  const [avisoAtajo, setAvisoAtajo] = useState<string | null>(null);

  useEffect(() => {
    if (typeof window === 'undefined' || typeof window.addEventListener !== 'function') {
      return;
    }

    const manejarTecla = (evento: KeyboardEvent) => {
      if (evento.key === 'F2' || evento.key === 'F3' || evento.key === 'F9') {
        evento.preventDefault();
        setAvisoAtajo(MENSAJES_ATAJO[evento.key]);
      }
    };

    window.addEventListener('keydown', manejarTecla);
    return () => {
      window.removeEventListener('keydown', manejarTecla);
    };
  }, []);

  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Ventanilla de Cajero" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <Text accessibilityRole="header" style={styles.titulo}>
          Ventanilla de Cajero — Apertura de Jornada
        </Text>

        <View style={styles.tarjeta}>
          <Text style={styles.subtitulo}>Atajos rápidos de ventanilla</Text>
          <Text style={styles.descripcion}>
            Presiona F2, F3 o F9 en el teclado (o usa los botones) para previsualizar las acciones rápidas.
          </Text>

          <View style={styles.filaAtajos}>
            <TouchableOpacity
              style={styles.botonAtajo}
              onPress={() => setAvisoAtajo(MENSAJES_ATAJO.F2)}
              accessibilityRole="button">
              <Text style={styles.textoAtajo}>F2 · Depósito</Text>
            </TouchableOpacity>
            <TouchableOpacity
              style={styles.botonAtajo}
              onPress={() => setAvisoAtajo(MENSAJES_ATAJO.F3)}
              accessibilityRole="button">
              <Text style={styles.textoAtajo}>F3 · Retiro</Text>
            </TouchableOpacity>
            <TouchableOpacity
              style={styles.botonAtajo}
              onPress={() => setAvisoAtajo(MENSAJES_ATAJO.F9)}
              accessibilityRole="button">
              <Text style={styles.textoAtajo}>F9 · Estado de caja</Text>
            </TouchableOpacity>
          </View>

          {avisoAtajo ? (
            <View style={styles.bannerAviso} testID="aviso-atajo">
              <Text style={styles.textoAviso}>{avisoAtajo}</Text>
            </View>
          ) : null}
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
    gap: 12,
  },
  subtitulo: {
    fontSize: 16,
    fontWeight: '700',
    color: Colors.primary[500],
  },
  descripcion: {
    fontSize: 14,
    color: Colors.text.secondary,
  },
  filaAtajos: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  botonAtajo: {
    minHeight: 44,
    paddingHorizontal: 16,
    paddingVertical: 10,
    borderRadius: 12,
    backgroundColor: Colors.primary[50],
    borderWidth: 1,
    borderColor: Colors.primary[500],
    justifyContent: 'center',
  },
  textoAtajo: {
    color: Colors.primary[500],
    fontWeight: '600',
    fontSize: 14,
  },
  bannerAviso: {
    padding: 12,
    borderRadius: 12,
    backgroundColor: '#FFFBEB',
    borderWidth: 1,
    borderColor: Colors.accent[500],
  },
  textoAviso: {
    fontSize: 14,
    color: Colors.primary[900],
    fontWeight: '500',
  },
});
