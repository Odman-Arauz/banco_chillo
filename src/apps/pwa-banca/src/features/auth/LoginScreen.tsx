import React, { useRef, useState } from 'react';
import {
  ActivityIndicator,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from 'react-native';
import { apiFetch, ErrorApi } from '../../core/api';
import { leerRoles, ROLES_BANCARIOS, rutaInicialPorRoles, useSesionStore } from '../../core/sesion';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

interface LoginScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
  alRequerirMfa?: (tokenDesafio: string) => void;
}

interface RespuestaIniciarSesion {
  requiereMfa: boolean;
  accessToken: string | null;
  expiraEn: string | null;
  refreshToken: string | null;
  tokenDesafio: string | null;
  roles: string[];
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

export function LoginScreen({ alNavegar, alRequerirMfa }: LoginScreenProps) {
  const [identificacion, setIdentificacion] = useState('');
  const [clave, setClave] = useState('');
  const [rolSeleccionado, setRolSeleccionado] = useState<string>(ROLES_BANCARIOS.Socio);
  const [cargando, setCargando] = useState(false);
  const [cargandoDev, setCargandoDev] = useState(false);
  const [errorIdentificacion, setErrorIdentificacion] = useState<string | null>(null);
  const [errorClave, setErrorClave] = useState<string | null>(null);
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null);

  const inputIdentificacionRef = useRef<React.ComponentRef<typeof TextInput>>(null);
  const inputClaveRef = useRef<React.ComponentRef<typeof TextInput>>(null);

  const iniciarSesion = useSesionStore((s) => s.iniciarSesion);
  const mostrarModoDesarrollo = typeof __DEV__ !== 'undefined' && __DEV__;

  const manejarLoginReal = async () => {
    setErrorIdentificacion(null);
    setErrorClave(null);
    setErrorGeneral(null);

    const idLimpia = identificacion.trim();
    if (!/^\d{10}$/.test(idLimpia)) {
      setErrorIdentificacion('Ingresa una identificación válida de 10 dígitos.');
      inputIdentificacionRef.current?.focus();
      return;
    }

    if (!clave) {
      setErrorClave('Ingresa tu clave.');
      inputClaveRef.current?.focus();
      return;
    }

    setCargando(true);
    try {
      const respuesta = await apiFetch<RespuestaIniciarSesion>('/auth/login', {
        method: 'POST',
        body: JSON.stringify({ identificacion: idLimpia, clave }),
        omitirRenovacion: true,
      });

      if (respuesta.requiereMfa && respuesta.tokenDesafio) {
        alRequerirMfa?.(respuesta.tokenDesafio);
        return;
      }

      if (!respuesta.accessToken) {
        setErrorGeneral('No se recibió un token de acceso válido.');
        return;
      }

      iniciarSesion(respuesta.accessToken, respuesta.refreshToken);
      const roles = leerRoles(respuesta.accessToken);
      alNavegar?.(rutaInicialPorRoles(roles));
    } catch (err) {
      if (err instanceof ErrorApi) {
        if (err.estado === 401) {
          setErrorGeneral('Identificación o clave incorrectas');
        } else if (err.estado === 422) {
          setErrorGeneral(err.mensaje);
        } else if (err.estado === 429) {
          setErrorGeneral('Demasiados intentos. Espera un minuto');
        } else {
          const errId = err.errores?.Identificacion?.[0] ?? err.errores?.identificacion?.[0];
          const errClaveResp = err.errores?.Clave?.[0] ?? err.errores?.clave?.[0];
          if (errId) {
            setErrorIdentificacion(errId);
            inputIdentificacionRef.current?.focus();
          }
          if (errClaveResp) {
            setErrorClave(errClaveResp);
            if (!errId) inputClaveRef.current?.focus();
          }
          if (!errId && !errClaveResp) {
            setErrorGeneral(err.mensaje);
          }
        }
      } else {
        setErrorGeneral('No se pudo conectar con el servicio de autenticación.');
      }
    } finally {
      setCargando(false);
    }
  };

  const manejarLoginDesarrollo = async () => {
    setErrorGeneral(null);
    setErrorIdentificacion(null);
    setErrorClave(null);
    setCargandoDev(true);
    try {
      const respuesta = await apiFetch<RespuestaTokenDesarrollo>(
        `/auth/token-desarrollo?rol=${encodeURIComponent(rolSeleccionado)}`,
        { method: 'POST', omitirRenovacion: true }
      );
      iniciarSesion(respuesta.accessToken);
      const roles = leerRoles(respuesta.accessToken);
      const destino = rutaInicialPorRoles(roles);
      alNavegar?.(destino);
    } catch (err) {
      const mensaje =
        err instanceof Error ? err.message : 'No se pudo obtener el token de desarrollo.';
      setErrorGeneral(mensaje);
    } finally {
      setCargandoDev(false);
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
            Ingresa tu identificación de 10 dígitos y tu clave para acceder a la banca digital.
          </Text>

          <View style={styles.grupoCampo}>
            <Text style={styles.etiqueta} nativeID="label-identificacion">
              Identificación (10 dígitos)
            </Text>
            <TextInput
              ref={inputIdentificacionRef}
              style={[styles.input, errorIdentificacion && styles.inputError]}
              value={identificacion}
              onChangeText={(texto) => {
                setIdentificacion(texto.replace(/\D/g, '').slice(0, 10));
                if (errorIdentificacion) setErrorIdentificacion(null);
              }}
              placeholder="Ej. 3000000046"
              placeholderTextColor={Colors.text.muted}
              keyboardType="numeric"
              maxLength={10}
              accessibilityLabel="Identificación"
              accessibilityLabelledBy="label-identificacion"
              returnKeyType="next"
              onSubmitEditing={() => inputClaveRef.current?.focus()}
              testID="input-identificacion"
            />
            {errorIdentificacion ? (
              <Text
                style={styles.textoErrorCampo}
                accessibilityRole="alert"
                accessibilityLiveRegion="polite"
                testID="error-identificacion">
                {errorIdentificacion}
              </Text>
            ) : null}
          </View>

          <View style={styles.grupoCampo}>
            <Text style={styles.etiqueta} nativeID="label-clave">
              Clave
            </Text>
            <TextInput
              ref={inputClaveRef}
              style={[styles.input, errorClave && styles.inputError]}
              value={clave}
              onChangeText={(texto) => {
                setClave(texto);
                if (errorClave) setErrorClave(null);
              }}
              placeholder="••••••••"
              placeholderTextColor={Colors.text.muted}
              secureTextEntry
              accessibilityLabel="Clave"
              accessibilityLabelledBy="label-clave"
              returnKeyType="done"
              onSubmitEditing={manejarLoginReal}
              testID="input-clave"
            />
            {errorClave ? (
              <Text
                style={styles.textoErrorCampo}
                accessibilityRole="alert"
                accessibilityLiveRegion="polite"
                testID="error-clave">
                {errorClave}
              </Text>
            ) : null}
          </View>

          {errorGeneral ? (
            <View
              style={styles.cajaError}
              accessibilityRole="alert"
              accessibilityLiveRegion="assertive"
              testID="error-login">
              <Text style={styles.textoError}>{errorGeneral}</Text>
            </View>
          ) : null}

          <TouchableOpacity
            style={[styles.botonPrimario, cargando && styles.botonDeshabilitado]}
            onPress={manejarLoginReal}
            disabled={cargando}
            accessibilityRole="button"
            testID="boton-iniciar-sesion">
            {cargando ? (
              <ActivityIndicator color={Colors.text.inverse} />
            ) : (
              <Text style={styles.textoPrimario}>Iniciar sesión</Text>
            )}
          </TouchableOpacity>

          {mostrarModoDesarrollo ? (
            <>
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

              <TouchableOpacity
                style={[styles.botonSecundario, cargandoDev && styles.botonDeshabilitado]}
                onPress={manejarLoginDesarrollo}
                disabled={cargandoDev}
                accessibilityRole="button"
                testID="boton-entrar-desarrollo">
                {cargandoDev ? (
                  <ActivityIndicator color={Colors.secondary[500]} />
                ) : (
                  <Text style={styles.textoSecundario}>Ingresar como {rolSeleccionado}</Text>
                )}
              </TouchableOpacity>
            </>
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
  inputError: {
    borderWidth: 1.5,
    borderColor: Colors.danger,
    backgroundColor: '#FEF2F2',
  },
  textoErrorCampo: {
    fontSize: 12,
    color: Colors.danger,
    fontWeight: '600',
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
