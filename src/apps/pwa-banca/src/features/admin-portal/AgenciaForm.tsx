import React, { useState } from 'react';
import { Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import {
  actualizarAgencia,
  Agencia,
  crearAgencia,
  desactivarAgencia,
  esConflicto409,
  MENSAJE_CONFLICTO_409,
} from './adminApi';

interface Props {
  agenciaInicial?: Agencia | null;
  onGuardado: (agencia: Agencia) => void;
  onRecargar?: () => void;
  onDesactivado?: (id: string) => void;
}

export function AgenciaForm({ agenciaInicial, onGuardado, onRecargar, onDesactivado }: Props) {
  const esEdicion = Boolean(agenciaInicial);

  const [codigo, setCodigo] = useState(agenciaInicial?.codigo ?? '');
  const [nombre, setNombre] = useState(agenciaInicial?.nombre ?? '');
  const [telefono, setTelefono] = useState(agenciaInicial?.telefono ?? '');
  const [direccion, setDireccion] = useState(agenciaInicial?.direccion ?? '');

  const [erroresCampo, setErroresCampo] = useState<Record<string, string>>({});
  const [conflicto409, setConflicto409] = useState(false);
  const [confirmandoBaja, setConfirmandoBaja] = useState(false);
  const [guardando, setGuardando] = useState(false);

  const validar = (): boolean => {
    const errs: Record<string, string> = {};
    if (!codigo.trim()) errs.codigo = 'El código es obligatorio.';
    if (!nombre.trim()) errs.nombre = 'El nombre es obligatorio.';
    if (!telefono.trim()) errs.telefono = 'El teléfono es obligatorio.';
    setErroresCampo(errs);
    return Object.keys(errs).length === 0;
  };

  const guardar = async () => {
    if (!validar()) return;
    setGuardando(true);
    setConflicto409(false);
    try {
      const resultado = esEdicion && agenciaInicial
        ? await actualizarAgencia(agenciaInicial.id, {
            codigo: codigo.trim(),
            nombre: nombre.trim(),
            telefono: telefono.trim(),
            direccion: direccion.trim(),
            version: agenciaInicial.version,
          })
        : await crearAgencia({
            codigo: codigo.trim(),
            nombre: nombre.trim(),
            telefono: telefono.trim(),
            direccion: direccion.trim(),
          });
      onGuardado(resultado);
    } catch (error) {
      if (esConflicto409(error)) {
        // No se limpian los inputs: el usuario conserva lo que escribió
        setConflicto409(true);
      } else {
        setErroresCampo({ general: error instanceof Error ? error.message : 'Error al guardar.' });
      }
    } finally {
      setGuardando(false);
    }
  };

  const confirmarDesactivar = async () => {
    if (!agenciaInicial) return;
    setGuardando(true);
    try {
      await desactivarAgencia(agenciaInicial.id);
      onDesactivado?.(agenciaInicial.id);
      setConfirmandoBaja(false);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <View style={styles.tarjeta}>
      <Text style={styles.titulo}>{esEdicion ? 'Editar agencia' : 'Nueva agencia'}</Text>

      {conflicto409 ? (
        <View style={styles.alerta409}>
          <Text style={styles.texto409}>{MENSAJE_CONFLICTO_409}</Text>
          {onRecargar ? (
            <Pressable style={styles.botonSecundario} onPress={onRecargar}>
              <Text style={styles.textoSecundario}>Recargar</Text>
            </Pressable>
          ) : null}
        </View>
      ) : null}

      {erroresCampo.general ? <Text style={styles.error}>{erroresCampo.general}</Text> : null}

      <Text style={styles.etiqueta}>Código</Text>
      <TextInput style={styles.input} value={codigo} onChangeText={setCodigo} placeholder="AG-002" />
      {erroresCampo.codigo ? <Text style={styles.error}>{erroresCampo.codigo}</Text> : null}

      <Text style={styles.etiqueta}>Nombre</Text>
      <TextInput style={styles.input} value={nombre} onChangeText={setNombre} placeholder="Agencia Centro" />
      {erroresCampo.nombre ? <Text style={styles.error}>{erroresCampo.nombre}</Text> : null}

      <Text style={styles.etiqueta}>Teléfono</Text>
      <TextInput style={styles.input} value={telefono} onChangeText={setTelefono} placeholder="022345678" />
      {erroresCampo.telefono ? <Text style={styles.error}>{erroresCampo.telefono}</Text> : null}

      <Text style={styles.etiqueta}>Dirección</Text>
      <TextInput style={styles.input} value={direccion} onChangeText={setDireccion} placeholder="Av. Principal" />

      <Pressable style={styles.botonPrimario} onPress={guardar} disabled={guardando}>
        <Text style={styles.textoPrimario}>{esEdicion ? 'Guardar cambios' : 'Crear agencia'}</Text>
      </Pressable>

      {esEdicion && !confirmandoBaja ? (
        <Pressable style={styles.botonPeligro} onPress={() => setConfirmandoBaja(true)}>
          <Text style={styles.textoPrimario}>Desactivar</Text>
        </Pressable>
      ) : null}

      {esEdicion && confirmandoBaja ? (
        <View style={styles.confirmacion}>
          <Text style={styles.etiqueta}>¿Confirmas desactivar esta agencia?</Text>
          <View style={styles.filaBotones}>
            <Pressable style={styles.botonPeligro} onPress={confirmarDesactivar} disabled={guardando}>
              <Text style={styles.textoPrimario}>Sí, desactivar</Text>
            </Pressable>
            <Pressable style={styles.botonSecundario} onPress={() => setConfirmandoBaja(false)}>
              <Text style={styles.textoSecundario}>Cancelar</Text>
            </Pressable>
          </View>
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  tarjeta: { backgroundColor: '#FFFFFF', borderRadius: 12, padding: 16, gap: 8, borderWidth: 1, borderColor: '#E2E8F0' },
  titulo: { fontSize: 18, fontWeight: '700', color: '#0F172A' },
  etiqueta: { fontSize: 14, fontWeight: '600', color: '#334155', marginTop: 4 },
  input: { borderWidth: 1, borderColor: '#CBD5E1', borderRadius: 8, padding: 10, fontSize: 15 },
  error: { color: '#B91C1C', fontSize: 13 },
  alerta409: { backgroundColor: '#FEF3C7', padding: 12, borderRadius: 8, borderWidth: 1, borderColor: '#F59E0B', gap: 8 },
  texto409: { color: '#92400E', fontWeight: '600' },
  confirmacion: { marginTop: 8, padding: 10, backgroundColor: '#FEE2E2', borderRadius: 8, gap: 8 },
  filaBotones: { flexDirection: 'row', gap: 8 },
  botonPrimario: { backgroundColor: '#0F766E', padding: 12, borderRadius: 8, alignItems: 'center', marginTop: 6 },
  botonPeligro: { backgroundColor: '#B91C1C', padding: 12, borderRadius: 8, alignItems: 'center', flex: 1 },
  botonSecundario: { backgroundColor: '#E2E8F0', padding: 12, borderRadius: 8, alignItems: 'center', flex: 1 },
  textoPrimario: { color: '#FFFFFF', fontWeight: '600' },
  textoSecundario: { color: '#0F172A', fontWeight: '600' },
});