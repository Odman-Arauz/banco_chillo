import React, { useEffect, useRef, useState } from 'react';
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
import { rutaInicialPorRoles, useSesionStore } from '../../core/sesion';
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

interface ActivarMfaScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
}

interface MfaActivacionDto {
  uriOtpauth: string;
  clave: string;
}

export function ActivarMfaScreen({ alNavegar }: ActivarMfaScreenProps) {
  const [datosMfa, setDatosMfa] = useState<MfaActivacionDto | null>(null);
  const [cargandoSecreto, setCargandoSecreto] = useState(true);
  const [codigo, setCodigo] = useState('');
  const [confirmando, setConfirmando] = useState(false);
  const [activado, setActivado] = useState(false);
  const [errorCampo, setErrorCampo] = useState<string | null>(null);
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null);
  const inputCodigoRef = useRef<React.ComponentRef<typeof TextInput>>(null);

  const roles = useSesionStore((s) => s.roles);

  useEffect(() => {
    let activo = true;
    apiFetch<MfaActivacionDto>('/auth/mfa/activar', { method: 'POST' })
      .then((resultado) => {
        if (activo) {
          setDatosMfa(resultado);
          setErrorGeneral(null);
        }
      })
      .catch((err) => {
        if (activo) {
          const mensaje =
            err instanceof ErrorApi
              ? err.mensaje
              : 'No se pudo generar la clave para tu aplicación de autenticación.';
          setErrorGeneral(mensaje);
        }
      })
      .finally(() => {
        if (activo) {
          setCargandoSecreto(false);
        }
      });

    return () => {
      activo = false;
    };
  }, []);

  const manejarConfirmar = async () => {
    setErrorCampo(null);
    setErrorGeneral(null);

    const codigoLimpio = codigo.trim();
    if (!/^\d{6}$/.test(codigoLimpio)) {
      setErrorCampo('Ingresa el código de 6 dígitos generado por tu app.');
      inputCodigoRef.current?.focus();
      return;
    }

    setConfirmando(true);
    try {
      await apiFetch<void>('/auth/mfa/confirmar', {
        method: 'POST',
        body: JSON.stringify({ codigo: codigoLimpio }),
      });
      setActivado(true);
    } catch (err) {
      if (err instanceof ErrorApi) {
        setErrorGeneral(err.mensaje);
      } else {
        setErrorGeneral('No se pudo confirmar la activación del segundo factor.');
      }
    } finally {
      setConfirmando(false);
    }
  };

  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Configurar Segundo Factor (MFA)" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <View style={styles.tarjeta}>
          <Text accessibilityRole="header" style={styles.titulo}>
            Activar Autenticación en Dos Pasos (TOTP)
          </Text>
          <Text style={styles.subtitulo}>
            Agrega la clave secreta en Google Authenticator, Authy o tu gestor de contraseñas y luego confirma con un código de 6 dígitos.
          </Text>

          {cargandoSecreto ? (
            <View style={styles.estadoCarga} testID="cargando-mfa">
              <ActivityIndicator color={Colors.primary[500]} />
              <Text style={styles.textoSecundarioInfo}>Generando clave MFA…</Text>
            </View>
          ) : datosMfa ? (
            <View style={styles.cajaSecreto}>
              <Text style={styles.etiqueta}>Clave manual (Base32)</Text>
              <Text selectable style={styles.claveTexto} testID="clave-mfa">
                {datosMfa.clave}
              </Text>
              <Text style={styles.etiqueta}>URI otpauth</Text>
              <Text selectable style={styles.uriTexto}>
                {datosMfa.uriOtpauth}
              </Text>
            </View>
          ) : null}

          {activado ? (
            <View style={styles.cajaExito} testID="mfa-activado-exito">
              <Text style={styles.textoExito}>
                Segundo factor (MFA) activado correctamente. Se solicitará en tu próximo inicio de sesión.
              </Text>
              <TouchableOpacity
                style={styles.botonPrimario}
                onPress={() => alNavegar?.(rutaInicialPorRoles(roles))}
                accessibilityRole="button">
                <Text style={styles.textoPrimario}>Volver a mi panel</Text>
              </TouchableOpacity>
            </View>
          ) : (
            <>
              <View style={styles.grupoCampo}>
                <Text style={styles.etiqueta} nativeID="label-confirmar-mfa">
                  Código de confirmación (6 dígitos)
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
                  accessibilityLabel="Código de confirmación de 6 dígitos"
                  accessibilityLabelledBy="label-confirmar-mfa"
                  returnKeyType="done"
                  onSubmitEditing={manejarConfirmar}
                  testID="input-confirmar-mfa"
                />
                {errorCampo ? (
                  <Text
                    style={styles.textoErrorCampo}
                    accessibilityRole="alert"
                    accessibilityLiveRegion="polite">
                    {errorCampo}
                  </Text>
                ) : null}
              </View>

              {errorGeneral ? (
                <View style={styles.cajaError} accessibilityRole="alert" accessibilityLiveRegion="assertive">
                  <Text style={styles.textoError}>{errorGeneral}</Text>
                </View>
              ) : null}

              <TouchableOpacity
                style={[styles.botonPrimario, (confirmando || cargandoSecreto) && styles.botonDeshabilitado]}
                onPress={manejarConfirmar}
                disabled={confirmando || cargandoSecreto}
                accessibilityRole="button"
                testID="boton-confirmar-mfa">
                {confirmando ? (
                  <ActivityIndicator color={Colors.text.inverse} />
                ) : (
                  <Text style={styles.textoPrimario}>Confirmar activación</Text>
                )}
              </TouchableOpacity>
            </>
          )}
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
    maxWidth: 520,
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
  estadoCarga: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    paddingVertical: 12,
  },
  textoSecundarioInfo: {
    fontSize: 14,
    color: Colors.text.secondary,
  },
  cajaSecreto: {
    backgroundColor: Colors.primary[50],
    borderWidth: 1,
    borderColor: '#C7D2FE',
    borderRadius: 12,
    padding: 16,
    gap: 6,
  },
  claveTexto: {
    fontSize: 18,
    fontWeight: '700',
    color: Colors.primary[500],
    letterSpacing: 2,
    marginBottom: 8,
  },
  uriTexto: {
    fontSize: 12,
    color: Colors.text.secondary,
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
  cajaExito: {
    padding: 16,
    borderRadius: 12,
    backgroundColor: '#ECFDF5',
    borderWidth: 1,
    borderColor: Colors.success,
    gap: 12,
  },
  textoExito: {
    fontSize: 14,
    color: '#065F46',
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
});
