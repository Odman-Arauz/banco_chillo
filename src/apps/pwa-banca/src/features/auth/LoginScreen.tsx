import React, { useState } from 'react';
import {
  ActivityIndicator,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from 'react-native';
import { apiFetch } from '../../core/api';
import { leerRoles, ROLES_BANCARIOS, rutaInicialPorRoles, useSesionStore } from '../../core/sesion';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

interface LoginScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
}

interface RespuestaTokenDesarrollo {
  accessToken: string;
  tipo: string;
  rol: string;
}

const OPCIONES_ROL = [
  { rol: ROLES_BANCARIOS.Socio, etiqueta: 'Socio (Banca Personal)' },
  { rol: ROLES_BANCARIOS.Cajero, etiqueta: 'Cajero (Ventanilla)' },
  { rol: ROLES_BANCARIOS.SupervisorCaja, etiqueta: 'Supervisor de Caja' },
  { rol: ROLES_BANCARIOS.Admin, etiqueta: 'Administrador' },
  { rol: ROLES_BANCARIOS.SuperAdmin, etiqueta: 'Super Administrador' },
] as const;

export function LoginScreen({ alNavegar }: LoginScreenProps) {
  const [identificacion, setIdentificacion] = useState('');
  const [clave, setClave] = useState('');
  const [rolSeleccionado, setRolSeleccionado] = useState<string>(ROLES_BANCARIOS.Socio);
  const [cargando, setCargando] = useState(false);
  const [aviso, setAviso] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const iniciarSesion = useSesionStore((s) => s.iniciarSesion);

  const manejarLoginVisual = () => {
    setError(null);
    setAviso(
      'El acceso con credenciales reales (POST /api/v1/auth/login) se activará en la Semana 6. Usa el selector "Entrar como (desarrollo)".'
    );
  };

  const manejarLoginDesarrollo = async () => {
    setError(null);
    setAviso(null);
    setCargando(true);
    try {
      const respuesta = await apiFetch<RespuestaTokenDesarrollo>(
        `/auth/token-desarrollo?rol=${encodeURIComponent(rolSeleccionado)}`,
        { method: 'POST' }
      );
      iniciarSesion(respuesta.accessToken);
      const roles = leerRoles(respuesta.accessToken);
      const destino = rutaInicialPorRoles(roles);
      alNavegar?.(destino);
    } catch (err) {
      const mensaje = err instanceof Error ? err.message : 'No se pudo obtener el token de desarrollo.';
      setError(mensaje);
    } finally {
      setCargando(false);
    }
  };

  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Inicio de Sesión" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <View style={styles.tarjeta}>
          <Text accessibilityRole="header" style={styles.titulo}>
            Acceso Seguro — Banco Chillo
          </Text>
          <Text style={styles.subtitulo}>
            Ingresa tus credenciales o utiliza el acceso de desarrollo para probar los roles.
          </Text>

          <View style={styles.grupoCampo}>
            <Text style={styles.etiqueta}>Identificación</Text>
            <TextInput
              style={styles.input}
              value={identificacion}
              onChangeText={setIdentificacion}
              placeholder="Ej. 1710034065"
              placeholderTextColor={Colors.text.muted}
              accessibilityLabel="Identificación"
            />
          </View>

          <View style={styles.grupoCampo}>
            <Text style={styles.etiqueta}>Clave</Text>
            <TextInput
              style={styles.input}
              value={clave}
              onChangeText={setClave}
              placeholder="••••••••"
              placeholderTextColor={Colors.text.muted}
              secureTextEntry
              accessibilityLabel="Clave"
            />
          </View>

          <TouchableOpacity
            style={styles.botonSecundario}
            onPress={manejarLoginVisual}
            accessibilityRole="button">
            <Text style={styles.textoSecundario}>Iniciar sesión</Text>
          </TouchableOpacity>

          {aviso ? (
            <View style={styles.cajaAviso}>
              <Text style={styles.textoAviso}>{aviso}</Text>
            </View>
          ) : null}

          <View style={styles.divisor} />

          <Text style={styles.tituloSeccion}>Entrar como (desarrollo)</Text>
          <View style={styles.listaRoles}>
            {OPCIONES_ROL.map((opcion) => {
              const activo = rolSeleccionado === opcion.rol;
              return (
                <TouchableOpacity
                  key={opcion.rol}
                  style={[styles.opcionRol, activo && styles.opcionRolActiva]}
                  onPress={() => setRolSeleccionado(opcion.rol)}
                  accessibilityRole="button"
                  testID={`rol-${opcion.rol}`}>
                  <Text style={[styles.textoRol, activo && styles.textoRolActivo]}>
                    {opcion.etiqueta} ({opcion.rol})
                  </Text>
                </TouchableOpacity>
              );
            })}
          </View>

          {error ? (
            <View style={styles.cajaError} testID="error-login">
              <Text style={styles.textoError}>{error}</Text>
            </View>
          ) : null}

          <TouchableOpacity
            style={[styles.botonPrimario, cargando && styles.botonDeshabilitado]}
            onPress={manejarLoginDesarrollo}
            disabled={cargando}
            accessibilityRole="button"
            testID="boton-entrar-desarrollo">
            {cargando ? (
              <ActivityIndicator color={Colors.text.inverse} />
            ) : (
              <Text style={styles.textoPrimario}>Ingresar como {rolSeleccionado}</Text>
            )}
          </TouchableOpacity>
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
    flexGrow: 1,
    padding: 24,
    alignItems: 'center',
    justifyContent: 'center',
  },
  tarjeta: {
    width: '100%',
    maxWidth: 480,
    backgroundColor: Colors.surface,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E2E8F0',
    padding: 24,
    gap: 14,
  },
  titulo: {
    fontSize: 22,
    fontWeight: '700',
    color: Colors.primary[900],
  },
  subtitulo: {
    fontSize: 14,
    color: Colors.text.secondary,
    lineHeight: 20,
  },
  grupoCampo: {
    gap: 6,
  },
  etiqueta: {
    fontSize: 14,
    fontWeight: '600',
    color: Colors.text.primary,
  },
  input: {
    minHeight: 44,
    borderWidth: 1,
    borderColor: '#CBD5E1',
    borderRadius: 12,
    paddingHorizontal: 12,
    paddingVertical: 10,
    fontSize: 14,
    color: Colors.text.primary,
    backgroundColor: Colors.surface,
  },
  botonPrimario: {
    minHeight: 44,
    borderRadius: 12,
    backgroundColor: Colors.primary[500],
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 16,
    paddingVertical: 12,
  },
  botonDeshabilitado: {
    opacity: 0.7,
  },
  textoPrimario: {
    color: Colors.text.inverse,
    fontSize: 15,
    fontWeight: '600',
  },
  botonSecundario: {
    minHeight: 44,
    borderRadius: 12,
    borderWidth: 1.5,
    borderColor: Colors.secondary[500],
    backgroundColor: Colors.surface,
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 16,
    paddingVertical: 10,
  },
  textoSecundario: {
    color: Colors.secondary[500],
    fontSize: 14,
    fontWeight: '600',
  },
  divisor: {
    height: 1,
    backgroundColor: '#E2E8F0',
    marginVertical: 4,
  },
  tituloSeccion: {
    fontSize: 16,
    fontWeight: '700',
    color: Colors.primary[500],
  },
  listaRoles: {
    gap: 8,
  },
  opcionRol: {
    minHeight: 44,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#CBD5E1',
    paddingHorizontal: 14,
    justifyContent: 'center',
    backgroundColor: Colors.background,
  },
  opcionRolActiva: {
    borderColor: Colors.primary[500],
    backgroundColor: Colors.primary[50],
  },
  textoRol: {
    fontSize: 14,
    color: Colors.text.primary,
    fontWeight: '500',
  },
  textoRolActivo: {
    color: Colors.primary[500],
    fontWeight: '700',
  },
  cajaAviso: {
    padding: 12,
    borderRadius: 12,
    backgroundColor: '#FFFBEB',
    borderWidth: 1,
    borderColor: Colors.accent[500],
  },
  textoAviso: {
    fontSize: 13,
    color: Colors.primary[900],
  },
  cajaError: {
    padding: 12,
    borderRadius: 12,
    backgroundColor: '#FEF2F2',
    borderWidth: 1,
    borderColor: Colors.danger,
  },
  textoError: {
    fontSize: 13,
    color: Colors.danger,
    fontWeight: '600',
  },
});
