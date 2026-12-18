import React, { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { resolverClaveIdempotencia } from '../../core/idempotencia';
import {
  consultarCuenta,
  CuentaConsulta,
  registrarDeposito,
  requiereDeclaracionFondos,
  ResultadoOperacionCaja,
} from './cajeroApi';

interface Props {
  onComprobante?: (resultado: ResultadoOperacionCaja) => void;
}

export function DepositoScreen({ onComprobante }: Props) {
  const [numeroCuenta, setNumeroCuenta] = useState('');
  const [cuenta, setCuenta] = useState<CuentaConsulta | null>(null);
  const [montoTexto, setMontoTexto] = useState('');
  const [declaracionFondos, setDeclaracionFondos] = useState('');
  const [estadoIdem, setEstadoIdem] = useState<{ firmaDatos: string; clave: string } | null>(null);

  const [cargando, setCargando] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const monto = Number(montoTexto.replace(',', '.'));
  const exigeDeclaracion = requiereDeclaracionFondos(monto);

  const buscar = async () => {
    setError(null);
    setCuenta(null);
    if (!numeroCuenta.trim()) {
      setError('Ingresa el número de cuenta.');
      return;
    }
    setCargando(true);
    try {
      setCuenta(await consultarCuenta(numeroCuenta.trim()));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No se encontró la cuenta.');
    } finally {
      setCargando(false);
    }
  };

  const enviar = async () => {
    setError(null);
    if (!cuenta) {
      setError('Primero busca una cuenta válida.');
      return;
    }
    if (!Number.isFinite(monto) || monto <= 0) {
      setError('Ingresa un monto mayor a $0.00.');
      return;
    }
    if (exigeDeclaracion && !declaracionFondos.trim()) {
      setError('Para depósitos mayores a $5000.00 la declaración de fondos es obligatoria.');
      return;
    }

    const firma = JSON.stringify({
      cuenta: cuenta.numeroCuenta,
      monto,
      declaracionFondos: declaracionFondos.trim(),
    });
    const idem = resolverClaveIdempotencia(estadoIdem, firma);
    setEstadoIdem(idem);

    setCargando(true);
    try {
      const res = await registrarDeposito(
        {
          numeroCuenta: cuenta.numeroCuenta,
          monto,
          declaracionFondos: exigeDeclaracion ? declaracionFondos.trim() : undefined,
        },
        idem.clave
      );
      onComprobante?.(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No se pudo registrar el depósito.');
    } finally {
      setCargando(false);
    }
  };

  return (
    <ScrollView contentContainerStyle={styles.contenedor}>
      <Text style={styles.titulo}>Depósito en Ventanilla (F2)</Text>

      {error ? (
        <View style={styles.errorBox}>
          <Text style={styles.errorText}>{error}</Text>
        </View>
      ) : null}

      <View style={styles.tarjeta}>
        <Text style={styles.etiqueta}>Número de cuenta</Text>
        <View style={styles.filaBusqueda}>
          <TextInput
            style={[styles.input, { flex: 1 }]}
            value={numeroCuenta}
            onChangeText={setNumeroCuenta}
            placeholder="2200123456"
          />
          <Pressable style={styles.botonSecundario} onPress={buscar} disabled={cargando}>
            <Text style={styles.textoSecundario}>Buscar</Text>
          </Pressable>
        </View>

        {cuenta ? (
          <View style={styles.titularBox}>
            <Text style={styles.titularTexto}>Titular: {cuenta.titular}</Text>
            <Text style={styles.titularSub}>Estado: {cuenta.estado}</Text>
          </View>
        ) : null}

        <Text style={styles.etiqueta}>Monto (USD)</Text>
        <TextInput
          style={styles.input}
          value={montoTexto}
          onChangeText={setMontoTexto}
          keyboardType="decimal-pad"
          placeholder="0.00"
        />

        {exigeDeclaracion ? (
          <>
            <Text style={styles.etiqueta}>Declaración de origen de fondos (obligatoria &gt; $5,000.00)</Text>
            <TextInput
              style={styles.input}
              value={declaracionFondos}
              onChangeText={setDeclaracionFondos}
              placeholder="Ej. Ahorros personales / venta de vehículo"
            />
          </>
        ) : null}

        <Pressable style={styles.botonPrimario} onPress={enviar} disabled={cargando}>
          {cargando ? <ActivityIndicator color="#FFFFFF" /> : <Text style={styles.textoPrimario}>Registrar depósito</Text>}
        </Pressable>
      </View>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  contenedor: { padding: 16, gap: 12 },
  titulo: { fontSize: 22, fontWeight: '700', color: '#0F172A' },
  tarjeta: { backgroundColor: '#FFFFFF', borderRadius: 12, padding: 16, gap: 10, borderWidth: 1, borderColor: '#E2E8F0' },
  etiqueta: { fontSize: 14, fontWeight: '600', color: '#334155' },
  filaBusqueda: { flexDirection: 'row', gap: 8, alignItems: 'center' },
  input: { borderWidth: 1, borderColor: '#CBD5E1', borderRadius: 8, padding: 10, fontSize: 16 },
  titularBox: { backgroundColor: '#F0FDF4', padding: 10, borderRadius: 8, borderWidth: 1, borderColor: '#86EFAC' },
  titularTexto: { fontSize: 15, fontWeight: '700', color: '#14532D' },
  titularSub: { fontSize: 13, color: '#166534' },
  errorBox: { backgroundColor: '#FEE2E2', padding: 12, borderRadius: 8, borderWidth: 1, borderColor: '#EF4444' },
  errorText: { color: '#991B1B' },
  botonPrimario: { backgroundColor: '#0F766E', padding: 12, borderRadius: 8, alignItems: 'center', marginTop: 6 },
  textoPrimario: { color: '#FFFFFF', fontWeight: '600', fontSize: 15 },
  botonSecundario: { backgroundColor: '#E2E8F0', paddingVertical: 12, paddingHorizontal: 14, borderRadius: 8 },
  textoSecundario: { color: '#0F172A', fontWeight: '600' },
});