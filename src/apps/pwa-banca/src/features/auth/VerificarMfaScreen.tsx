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
import { leerRoles, rutaInicialPorRoles, useSesionStore } from '../../core/sesion';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

interface VerificarMfaScreenProps {
  tokenDesafio?: string;
  alNavegar?: (ruta: RutaCabecera) => void;
  alVolverLogin?: () => void;
}

interface RespuestaVerificarMfa {
  accessToken: string | null;
  refreshToken: string | null;
}

export function VerificarMfaScreen({
  tokenDesafio,
  alNavegar,
  alVolverLogin,
}: VerificarMfaScreenProps) {
  const [codigo, setCodigo] = useState('');
  const [cargando, setCargando] = useState(false);
  const [errorCampo, setErrorCampo] = useState<string | null>(null);
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null);
  const inputCodigoRef = useRef<React.ComponentRef<typeof TextInput>>(null);

  const iniciarSesion = useSesionStore((s) => s.iniciarSesion);

  const manejarVerificar = async () => {
    setErrorCampo(null);
    setErrorGeneral(null);

    if (!tokenDesafio) {
      setErrorGeneral('El desafío MFA no está disponible. Inicia sesión nuevamente.');
      return;
    }

    const codigoLimpio = codigo.trim();
    if (!/^\d{6}$/.test(codigoLimpio)) {
      setErrorCampo('Ingresa un código de verificación de 6 dígitos.');
      inputCodigoRef.current?.focus();
      return;
    }

    setCargando(true);
    try {
      const respuesta = await apiFetch<RespuestaVerificarMfa>('/auth/mfa/verificar', {
        method: 'POST',
        body: JSON.stringify({ tokenDesafio, codigo: codigoLimpio }),
        omitirRenovacion: true,
      });

      if (!respuesta.accessToken) {
        setErrorGeneral('No se recibió el token de acceso tras verificar el segundo factor.');
        return;
      }

      iniciarSesion(respuesta.accessToken, respuesta.refreshToken);
      const roles = leerRoles(respuesta.accessToken);
      alNavegar?.(rutaInicialPorRoles(roles));
    } catch (err) {
      if (err instanceof ErrorApi) {
        if (err.estado === 429) {
          setErrorGeneral('Demasiados intentos. Espera un minuto');
        } else {
          setErrorGeneral(err.mensaje);
        }
      } else {
        setErrorGeneral('No se pudo verificar el código de seguridad.');
      }
    } finally {
      setCargando(false);
    }
  };

  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Verificación en Dos Pasos (MFA)" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <View style={styles.tarjeta}>
          <Text accessibilityRole="header" style={styles.titulo}>
            Segundo Factor de Autenticación
          </Text>
          <Text style={styles.subtitulo}>
            Ingresa el código temporal de 6 dígitos generado por tu aplicación autenticadora.
          </Text>

          <View style={styles.grupoCampo}>
            <Text style={styles.etiqueta} nativeID="label-codigo-mfa">
              Código de verificación (6 dígitos)
            </Text>
            <TextInput
              ref={inputCodigoRef}
              style={[styles.input, errorCampo && styles.inputError]}
              value={codigo}
              onChangeText={(texto) => {
                setCodigo(texto.replace(/\D/g, '').slice(0, 6));
                if (errorCampo) setErrorCampo(null);
              }}
              placeholder="000000"
              placeholderTextColor={Colors.text.muted}
              keyboardType="numeric"
              maxLength={6}
              accessibilityLabel="Código de verificación de 6 dígitos"
              accessibilityLabelledBy="label-codigo-mfa"
              returnKeyType="done"
              onSubmitEditing={manejarVerificar}
              testID="input-codigo-mfa"
            />
            {errorCampo ? (
              <Text
                style={styles.textoErrorCampo}
                accessibilityRole="alert"
                accessibilityLiveRegion="polite"
                testID="error-campo-mfa">
                {errorCampo}
              </Text>
            ) : null}
          </View>

          {errorGeneral ? (
            <View
              style={styles.cajaError}
              accessibilityRole="alert"
              accessibilityLiveRegion="assertive"
              testID="error-general-mfa">
              <Text style={styles.textoError}>{errorGeneral}</Text>
            </View>
          ) : null}

          <TouchableOpacity
            style={[styles.botonPrimario, cargando && styles.botonDeshabilitado]}
            onPress={manejarVerificar}
            disabled={cargando}
            accessibilityRole="button"
            testID="boton-verificar-mfa">
            {cargando ? (
              <ActivityIndicator color={Colors.text.inverse} />
            ) : (
              <Text style={styles.textoPrimario}>Verificar código</Text>
            )}
          </TouchableOpacity>

          <TouchableOpacity
            style={styles.botonSecundario}
            onPress={() => (alVolverLogin ? alVolverLogin() : alNavegar?.('Login'))}
            accessibilityRole="button">
            <Text style={styles.textoSecundario}>Volver al inicio de sesión</Text>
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
    maxWidth: 460,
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
    fontSize: 18,
    letterSpacing: 4,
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
  botonPrimario: {
    minHeight: 44,
    borderRadius: 12,
    backgroundColor: Colors.primary[500],
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 16,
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
  },
  textoSecundario: {
    color: Colors.secondary[500],
    fontSize: 14,
    fontWeight: '600',
  },
});
