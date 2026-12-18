import React, { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { formatearFecha, formatearMoneda } from '../../core/formato';
import { resolverClaveIdempotencia } from '../../core/idempotencia';
import { ejecutarTransferencia, TransferenciaComprobante } from './bancaPersonalApi';

type Paso = 'datos' | 'confirmacion' | 'comprobante';

interface Props {
  cuentaOrigenInicial?: string;
}

export function TransferirScreen({ cuentaOrigenInicial = '' }: Props) {
  const [paso, setPaso] = useState<Paso>('datos');
  const [cuentaOrigen, setCuentaOrigen] = useState(cuentaOrigenInicial);
  const [cuentaDestino, setCuentaDestino] = useState('');
  const [montoTexto, setMontoTexto] = useState('');
  const [descripcion, setDescripcion] = useState('');

  const [estadoIdempotencia, setEstadoIdempotencia] = useState<{
    firmaDatos: string;
    clave: string;
  } | null>(null);

  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [comprobante, setComprobante] = useState<TransferenciaComprobante | null>(null);

  const montoNumero = Number(montoTexto.replace(',', '.'));

  const irAConfirmacion = () => {
    setError(null);
    if (!cuentaOrigen.trim() || !cuentaDestino.trim()) {
      setError('Ingresa la cuenta de origen y la cuenta de destino.');
      return;
    }
    if (!Number.isFinite(montoNumero) || montoNumero <= 0) {
      setError('Ingresa un monto válido mayor a $0.00.');
      return;
    }

    const firma = JSON.stringify({
      cuentaOrigen: cuentaOrigen.trim(),
      cuentaDestino: cuentaDestino.trim(),
      monto: montoNumero,
      descripcion: descripcion.trim(),
    });

    // Solo cambia la clave si el usuario modificó los datos
    setEstadoIdempotencia((prev) => resolverClaveIdempotencia(prev, firma));
    setPaso('confirmacion');
  };

  const confirmarYEnviar = async () => {
    if (!estadoIdempotencia) return;
    setEnviando(true);
    setError(null);
    try {
      const resultado = await ejecutarTransferencia(
        {
          cuentaOrigen: cuentaOrigen.trim(),
          cuentaDestino: cuentaDestino.trim(),
          monto: montoNumero,
          descripcion: descripcion.trim() || 'Transferencia interna',
        },
        estadoIdempotencia.clave
      );
      setComprobante(resultado);
      setPaso('comprobante');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No se pudo completar la transferencia.');
    } finally {
      setEnviando(false);
    }
  };

  const reiniciar = () => {
    setPaso('datos');
    setCuentaDestino('');
    setMontoTexto('');
    setDescripcion('');
    setComprobante(null);
    setError(null);
    setEstadoIdempotencia(null);
  };

  return (
    <ScrollView contentContainerStyle={styles.contenedor}>
      <Text style={styles.titulo}>Transferir</Text>

      {error ? (
        <View style={styles.alertaError}>
          <Text style={styles.textoError}>{error}</Text>
        </View>
      ) : null}

      {paso === 'datos' && (
        <View style={styles.tarjeta}>
          <Text style={styles.etiqueta}>Cuenta origen</Text>
          <TextInput
            style={styles.input}
            value={cuentaOrigen}
            onChangeText={setCuentaOrigen}
            placeholder="Ej. 2200123456"
          />

          <Text style={styles.etiqueta}>Cuenta destino</Text>
          <TextInput
            style={styles.input}
            value={cuentaDestino}
            onChangeText={setCuentaDestino}
            placeholder="Ej. 2200654321"
          />

          <Text style={styles.etiqueta}>Monto (USD)</Text>
          <TextInput
            style={styles.input}
            value={montoTexto}
            onChangeText={setMontoTexto}
            keyboardType="decimal-pad"
            placeholder="50.00"
          />

          <Text style={styles.etiqueta}>Descripción (opcional)</Text>
          <TextInput
            style={styles.input}
            value={descripcion}
            onChangeText={setDescripcion}
            placeholder="Pago de servicios"
          />

          <Pressable style={styles.botonPrimario} onPress={irAConfirmacion}>
            <Text style={styles.textoBoton}>Continuar</Text>
          </Pressable>
        </View>
      )}

      {paso === 'confirmacion' && (
        <View style={styles.tarjeta}>
          <Text style={styles.subtitulo}>Confirma los datos</Text>
          <Text style={styles.fila}>Origen: {cuentaOrigen}</Text>
          <Text style={styles.fila}>Destino: {cuentaDestino}</Text>
          <Text style={styles.fila}>Monto: {formatearMoneda(montoNumero)}</Text>
          <Text style={styles.fila}>Detalle: {descripcion || 'Transferencia interna'}</Text>
          <Text style={styles.claveInfo}>Idempotency-Key: {estadoIdempotencia?.clave}</Text>

          <View style={styles.botonesFila}>
            <Pressable
              style={styles.botonSecundario}
              onPress={() => setPaso('datos')}
              disabled={enviando}
            >
              <Text style={styles.textoBotonSecundario}>Editar</Text>
            </Pressable>

            <Pressable
              style={styles.botonPrimario}
              onPress={confirmarYEnviar}
              disabled={enviando}
            >
              {enviando ? (
                <ActivityIndicator color="#FFFFFF" />
              ) : (
                <Text style={styles.textoBoton}>{error ? 'Reintentar' : 'Confirmar envío'}</Text>
              )}
            </Pressable>
          </View>
        </View>
      )}

      {paso === 'comprobante' && comprobante && (
        <View style={styles.tarjeta}>
          <Text style={styles.subtitulo}>Comprobante de transferencia</Text>
          <Text style={styles.fila}>Operación: {comprobante.idOperacion}</Text>
          <Text style={styles.fila}>Fecha: {formatearFecha(comprobante.fecha)}</Text>
          <Text style={styles.fila}>Origen: {comprobante.cuentaOrigen}</Text>
          <Text style={styles.fila}>Destino: {comprobante.cuentaDestino}</Text>
          <Text style={styles.fila}>Monto: {formatearMoneda(comprobante.monto)}</Text>
          <Text style={styles.fila}>Estado: {comprobante.estado}</Text>

          <Pressable style={styles.botonPrimario} onPress={reiniciar}>
            <Text style={styles.textoBoton}>Nueva transferencia</Text>
          </Pressable>
        </View>
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  contenedor: { padding: 16, gap: 12 },
  titulo: { fontSize: 22, fontWeight: '700', color: '#0F172A' },
  subtitulo: { fontSize: 18, fontWeight: '600', color: '#0F172A', marginBottom: 8 },
  tarjeta: { backgroundColor: '#FFFFFF', borderRadius: 12, padding: 16, gap: 8, borderWidth: 1, borderColor: '#E2E8F0' },
  etiqueta: { fontSize: 14, fontWeight: '600', color: '#334155', marginTop: 4 },
  input: { borderWidth: 1, borderColor: '#CBD5E1', borderRadius: 8, padding: 10, fontSize: 16 },
  fila: { fontSize: 15, color: '#1E293B' },
  claveInfo: { fontSize: 11, color: '#64748B', marginTop: 6 },
  alertaError: { backgroundColor: '#FEE2E2', padding: 12, borderRadius: 8, borderWidth: 1, borderColor: '#EF4444' },
  textoError: { color: '#991B1B', fontSize: 14 },
  botonesFila: { flexDirection: 'row', gap: 10, marginTop: 12 },
  botonPrimario: { backgroundColor: '#0F766E', paddingVertical: 12, paddingHorizontal: 16, borderRadius: 8, alignItems: 'center', marginTop: 8, flex: 1 },
  textoBoton: { color: '#FFFFFF', fontWeight: '600', fontSize: 15 },
  botonSecundario: { backgroundColor: '#E2E8F0', paddingVertical: 12, paddingHorizontal: 16, borderRadius: 8, alignItems: 'center', marginTop: 8 },
  textoBotonSecundario: { color: '#0F172A', fontWeight: '600', fontSize: 15 },
});