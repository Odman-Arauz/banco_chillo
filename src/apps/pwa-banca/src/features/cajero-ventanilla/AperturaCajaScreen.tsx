import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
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
import { CabeceraBancaria, RutaCabecera } from '../../shared/components/CabeceraBancaria';
import { Colors } from '../../shared/design-tokens/colors';

export interface DenominacionDto {
  id: number;
  tipo: string;
  valor: number;
}

export interface AperturaDenominacionDto {
  id: number;
  denominacionId: number;
  valorUnitario: number;
  cantidad: number;
  subtotal: number;
}

export interface SesionCajaDto {
  id: string;
  ventanillaId: number;
  cajeroId: string;
  fechaApertura: string;
  saldoInicial: number;
  estado: string;
  desglose: AperturaDenominacionDto[];
}

interface AperturaCajaScreenProps {
  alNavegar?: (ruta: RutaCabecera) => void;
  ventanillaIdInicial?: number;
}

const MENSAJES_ATAJO: Record<'F2' | 'F3' | 'F9', string> = {
  F2: 'Atajo F2: Depósito en ventanilla estará disponible en la Semana 7.',
  F3: 'Atajo F3: Retiro en ventanilla estará disponible en la Semana 7.',
  F9: 'Atajo F9: Consulta de estado y saldo de caja estará disponible en la Semana 7.',
};

export function calcularTotalCentavos(
  denominaciones: readonly DenominacionDto[],
  cantidades: Readonly<Record<number, number>>
): number {
  return denominaciones.reduce((acumulado, den) => {
    const cantidad = Math.max(0, Math.floor(cantidades[den.id] || 0));
    return acumulado + Math.round(den.valor * 100) * cantidad;
  }, 0);
}

export function formatearCentavos(centavos: number): string {
  return `$${(centavos / 100).toFixed(2)}`;
}

function etiquetaDenominacion(den: DenominacionDto): string {
  const tipoLimpio = den.tipo.toUpperCase() === 'BILLETE' ? 'Billete' : 'Moneda';
  return `${tipoLimpio} $${den.valor.toFixed(2)}`;
}

export function AperturaCajaScreen({
  alNavegar,
  ventanillaIdInicial = 1,
}: AperturaCajaScreenProps) {
  const [cargando, setCargando] = useState(true);
  const [sesionActiva, setSesionActiva] = useState<SesionCajaDto | null>(null);
  const [denominaciones, setDenominaciones] = useState<DenominacionDto[]>([]);
  const [cantidades, setCantidades] = useState<Record<number, number>>({});
  const [ventanillaTexto, setVentanillaTexto] = useState(String(ventanillaIdInicial));
  const [errorVentanilla, setErrorVentanilla] = useState<string | null>(null);
  const [confirmando, setConfirmando] = useState(false);
  const [enviando, setEnviando] = useState(false);
  const [errorCarga, setErrorCarga] = useState<string | null>(null);
  const [errorEnvio, setErrorEnvio] = useState<string | null>(null);
  const [avisoAtajo, setAvisoAtajo] = useState<string | null>(null);

  const inputVentanillaRef = useRef<React.ComponentRef<typeof TextInput>>(null);

  const consultarEstadoInicial = useCallback(async () => {
    try {
      const sesion = await apiFetch<SesionCajaDto>('/cajeros/sesiones/activa');
      return { sesion, listaDenominaciones: [] as DenominacionDto[] };
    } catch (err) {
      if (err instanceof ErrorApi && err.estado === 404) {
        const lista = await apiFetch<DenominacionDto[]>('/cajeros/denominaciones');
        return {
          sesion: null,
          listaDenominaciones: Array.isArray(lista) ? lista : [],
        };
      }
      throw err;
    }
  }, []);

  const cargarEstadoCaja = useCallback(async () => {
    setCargando(true);
    setErrorCarga(null);
    setErrorEnvio(null);
    try {
      const { sesion, listaDenominaciones } = await consultarEstadoInicial();
      setSesionActiva(sesion);
      setDenominaciones(listaDenominaciones);
    } catch (err) {
      setErrorCarga(
        err instanceof Error ? err.message : 'No se pudo consultar el estado de la caja.'
      );
    } finally {
      setCargando(false);
    }
  }, [consultarEstadoInicial]);

  useEffect(() => {
    let activo = true;
    consultarEstadoInicial()
      .then(({ sesion, listaDenominaciones }) => {
        if (activo) {
          setSesionActiva(sesion);
          setDenominaciones(listaDenominaciones);
          setErrorCarga(null);
        }
      })
      .catch((err) => {
        if (activo) {
          setErrorCarga(
            err instanceof Error ? err.message : 'No se pudo consultar el estado de la caja.'
          );
        }
      })
      .finally(() => {
        if (activo) {
          setCargando(false);
        }
      });

    return () => {
      activo = false;
    };
  }, [consultarEstadoInicial]);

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

  const totalCentavos = useMemo(
    () => calcularTotalCentavos(denominaciones, cantidades),
    [denominaciones, cantidades]
  );

  const actualizarCantidad = (denominacionId: number, texto: string) => {
    const soloDigitos = texto.replace(/\D/g, '');
    const valor = soloDigitos ? Math.min(10000, parseInt(soloDigitos, 10)) : 0;
    setCantidades((prev) => ({ ...prev, [denominacionId]: valor }));
  };

  const solicitarConfirmacion = () => {
    setErrorVentanilla(null);
    setErrorEnvio(null);
    const ventanillaId = parseInt(ventanillaTexto.trim(), 10);
    if (!Number.isInteger(ventanillaId) || ventanillaId <= 0) {
      setErrorVentanilla('Ingresa un ID de ventanilla válido mayor a 0.');
      inputVentanillaRef.current?.focus();
      return;
    }
    if (totalCentavos <= 0) {
      return;
    }
    setConfirmando(true);
  };

  const confirmarApertura = async () => {
    const ventanillaId = parseInt(ventanillaTexto.trim(), 10);
    if (!Number.isInteger(ventanillaId) || ventanillaId <= 0) {
      setConfirmando(false);
      setErrorVentanilla('Ingresa un ID de ventanilla válido mayor a 0.');
      inputVentanillaRef.current?.focus();
      return;
    }

    const desglose = denominaciones
      .map((den) => ({
        denominacionId: den.id,
        cantidad: Math.max(0, Math.floor(cantidades[den.id] || 0)),
      }))
      .filter((linea) => linea.cantidad > 0);

    setEnviando(true);
    setErrorEnvio(null);
    try {
      const sesionCreada = await apiFetch<SesionCajaDto>('/cajeros/sesiones/apertura', {
        method: 'POST',
        body: JSON.stringify({ ventanillaId, desglose }),
      });
      setSesionActiva(sesionCreada);
      setConfirmando(false);
    } catch (err) {
      setConfirmando(false);
      setErrorEnvio(
        err instanceof ErrorApi ? err.mensaje : 'No se pudo completar la apertura de caja.'
      );
    } finally {
      setEnviando(false);
    }
  };

  return (
    <View style={styles.pantalla}>
      <CabeceraBancaria tituloSeccion="Ventanilla de Cajero" alNavegar={alNavegar} />
      <ScrollView contentContainerStyle={styles.contenido}>
        <Text accessibilityRole="header" style={styles.titulo}>
          Ventanilla de Cajero — Apertura de Jornada
        </Text>

        {cargando ? (
          <View style={styles.tarjetaEstado} testID="cargando-caja">
            <ActivityIndicator color={Colors.primary[500]} />
            <Text style={styles.descripcion}>Consultando estado de caja…</Text>
          </View>
        ) : errorCarga ? (
          <View style={styles.tarjetaError} accessibilityRole="alert" testID="error-carga-caja">
            <Text style={styles.textoError}>{errorCarga}</Text>
            <TouchableOpacity
              style={styles.botonPeligro}
              onPress={cargarEstadoCaja}
              accessibilityRole="button">
              <Text style={styles.textoPrimario}>Reintentar</Text>
            </TouchableOpacity>
          </View>
        ) : sesionActiva ? (
          <View style={styles.tarjeta} testID="resumen-caja-abierta">
            <View style={styles.encabezadoResumen}>
              <Text style={styles.badgeAbierta}>Caja abierta</Text>
              <Text style={styles.detalleTexto}>Ventanilla #{sesionActiva.ventanillaId}</Text>
            </View>
            <Text style={styles.saldoInicial} testID="saldo-inicial-caja">
              ${sesionActiva.saldoInicial.toFixed(2)}
            </Text>
            <Text style={styles.descripcion}>
              Saldo inicial registrado · Estado: {sesionActiva.estado}
            </Text>

            {sesionActiva.desglose && sesionActiva.desglose.length > 0 ? (
              <View style={styles.listaDesglose}>
                {sesionActiva.desglose.map((linea) => (
                  <View key={linea.id} style={styles.filaResumen}>
                    <Text style={styles.detalleTexto}>
                      ${linea.valorUnitario.toFixed(2)} × {linea.cantidad}
                    </Text>
                    <Text style={styles.subtotalTexto}>${linea.subtotal.toFixed(2)}</Text>
                  </View>
                ))}
              </View>
            ) : null}
          </View>
        ) : (
          <View style={styles.tarjeta} testID="formulario-apertura-caja">
            <Text style={styles.subtitulo}>Conteo inicial de efectivo</Text>
            <Text style={styles.descripcion}>
              Ingresa la cantidad de billetes y monedas disponibles en tu gaveta para iniciar la jornada.
            </Text>

            <View style={styles.grupoCampo}>
              <Text style={styles.etiqueta} nativeID="label-ventanilla">
                Ventanilla asignada (ID)
              </Text>
              <TextInput
                ref={inputVentanillaRef}
                style={[styles.inputVentanilla, errorVentanilla && styles.inputError]}
                value={ventanillaTexto}
                onChangeText={(texto) => {
                  setVentanillaTexto(texto.replace(/\D/g, ''));
                  if (errorVentanilla) setErrorVentanilla(null);
                }}
                keyboardType="numeric"
                placeholder="1"
                placeholderTextColor={Colors.text.muted}
                accessibilityLabel="Ventanilla asignada"
                accessibilityLabelledBy="label-ventanilla"
                testID="input-ventanilla-id"
              />
              {errorVentanilla ? (
                <Text
                  style={styles.textoError}
                  accessibilityRole="alert"
                  accessibilityLiveRegion="polite">
                  {errorVentanilla}
                </Text>
              ) : null}
            </View>

            <View style={styles.listaDenominaciones}>
              {denominaciones.map((den) => {
                const cantidad = cantidades[den.id] || 0;
                const subtotalCentavos = Math.round(den.valor * 100) * cantidad;
                const etiqueta = etiquetaDenominacion(den);

                return (
                  <View key={den.id} style={styles.filaDenominacion}>
                    <Text style={styles.nombreDen}>{etiqueta}</Text>
                    <TextInput
                      style={styles.inputCantidad}
                      value={cantidad === 0 ? '' : String(cantidad)}
                      onChangeText={(texto) => actualizarCantidad(den.id, texto)}
                      placeholder="0"
                      placeholderTextColor={Colors.text.muted}
                      keyboardType="numeric"
                      accessibilityLabel={`Cantidad de ${etiqueta}`}
                      testID={`cantidad-den-${den.id}`}
                    />
                    <Text style={styles.subtotalTexto} testID={`subtotal-den-${den.id}`}>
                      {formatearCentavos(subtotalCentavos)}
                    </Text>
                  </View>
                );
              })}
            </View>

            <View style={styles.barraTotal}>
              <Text style={styles.etiquetaTotal}>Total inicial</Text>
              <Text style={styles.valorTotal} testID="total-apertura">
                {formatearCentavos(totalCentavos)}
              </Text>
            </View>

            {errorEnvio ? (
              <View
                style={styles.tarjetaError}
                accessibilityRole="alert"
                accessibilityLiveRegion="assertive"
                testID="error-envio-apertura">
                <Text style={styles.textoError}>{errorEnvio}</Text>
              </View>
            ) : null}

            {confirmando ? (
              <View style={styles.cajaConfirmacion} testID="confirmacion-apertura">
                <Text style={styles.textoConfirmacion}>
                  ¿Confirmas abrir la caja en Ventanilla #{ventanillaTexto.trim()} con saldo inicial de{' '}
                  {formatearCentavos(totalCentavos)}?
                </Text>
                <View style={styles.filaAcciones}>
                  <TouchableOpacity
                    style={[styles.botonPrimario, enviando && styles.botonDeshabilitado]}
                    onPress={confirmarApertura}
                    disabled={enviando}
                    accessibilityRole="button"
                    testID="boton-confirmar-apertura">
                    {enviando ? (
                      <ActivityIndicator color={Colors.text.inverse} />
                    ) : (
                      <Text style={styles.textoPrimario}>Confirmar apertura</Text>
                    )}
                  </TouchableOpacity>
                  <TouchableOpacity
                    style={styles.botonSecundario}
                    onPress={() => setConfirmando(false)}
                    disabled={enviando}
                    accessibilityRole="button">
                    <Text style={styles.textoSecundario}>Cancelar</Text>
                  </TouchableOpacity>
                </View>
              </View>
            ) : (
              <TouchableOpacity
                style={[
                  styles.botonPrimario,
                  (totalCentavos <= 0 || enviando) && styles.botonDeshabilitado,
                ]}
                onPress={solicitarConfirmacion}
                disabled={totalCentavos <= 0 || enviando}
                accessibilityRole="button"
                accessibilityState={{ disabled: totalCentavos <= 0 || enviando }}
                testID="boton-abrir-caja">
                <Text style={styles.textoPrimario}>Abrir caja</Text>
              </TouchableOpacity>
            )}
          </View>
        )}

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
    gap: 14,
  },
  tarjetaEstado: {
    backgroundColor: Colors.surface,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#E2E8F0',
    padding: 24,
    alignItems: 'center',
    gap: 10,
  },
  tarjetaError: {
    backgroundColor: '#FEF2F2',
    borderRadius: 12,
    borderWidth: 1,
    borderColor: Colors.danger,
    padding: 16,
    gap: 10,
  },
  textoError: {
    fontSize: 13,
    color: Colors.danger,
    fontWeight: '600',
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
  grupoCampo: {
    gap: 6,
  },
  etiqueta: {
    fontSize: 14,
    fontWeight: '600',
    color: Colors.text.primary,
  },
  inputVentanilla: {
    minHeight: 44,
    maxWidth: 160,
    borderWidth: 1,
    borderColor: '#CBD5E1',
    borderRadius: 12,
    paddingHorizontal: 12,
    fontSize: 14,
    color: Colors.text.primary,
    backgroundColor: Colors.surface,
  },
  inputError: {
    borderWidth: 1.5,
    borderColor: Colors.danger,
    backgroundColor: '#FEF2F2',
  },
  listaDenominaciones: {
    gap: 8,
  },
  filaDenominacion: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 12,
    paddingVertical: 6,
    borderBottomWidth: 1,
    borderBottomColor: '#F1F5F9',
  },
  nombreDen: {
    flex: 1,
    fontSize: 14,
    fontWeight: '600',
    color: Colors.text.primary,
  },
  inputCantidad: {
    minHeight: 44,
    width: 96,
    borderWidth: 1,
    borderColor: '#CBD5E1',
    borderRadius: 12,
    paddingHorizontal: 10,
    textAlign: 'center',
    fontSize: 14,
    color: Colors.text.primary,
    backgroundColor: Colors.surface,
  },
  subtotalTexto: {
    minWidth: 88,
    textAlign: 'right',
    fontSize: 14,
    fontWeight: '700',
    color: Colors.text.primary,
  },
  barraTotal: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    backgroundColor: Colors.primary[50],
    borderRadius: 12,
    padding: 16,
  },
  etiquetaTotal: {
    fontSize: 16,
    fontWeight: '700',
    color: Colors.primary[900],
  },
  valorTotal: {
    fontSize: 24,
    fontWeight: '700',
    color: Colors.primary[500],
  },
  cajaConfirmacion: {
    backgroundColor: '#FFFBEB',
    borderWidth: 1,
    borderColor: Colors.accent[500],
    borderRadius: 12,
    padding: 16,
    gap: 12,
  },
  textoConfirmacion: {
    fontSize: 14,
    fontWeight: '600',
    color: Colors.primary[900],
  },
  filaAcciones: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  botonPrimario: {
    minHeight: 44,
    borderRadius: 12,
    backgroundColor: Colors.primary[500],
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 18,
  },
  botonPeligro: {
    minHeight: 44,
    alignSelf: 'flex-start',
    borderRadius: 12,
    backgroundColor: Colors.danger,
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 16,
  },
  botonDeshabilitado: {
    backgroundColor: '#CBD5E1',
    opacity: 0.7,
  },
  textoPrimario: {
    color: Colors.text.inverse,
    fontSize: 14,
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
  encabezadoResumen: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  badgeAbierta: {
    backgroundColor: '#D1FAE5',
    color: '#065F46',
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: 9999,
    fontWeight: '700',
    fontSize: 13,
  },
  saldoInicial: {
    fontSize: 32,
    fontWeight: '700',
    color: Colors.primary[500],
  },
  listaDesglose: {
    gap: 6,
    paddingTop: 8,
    borderTopWidth: 1,
    borderTopColor: '#E2E8F0',
  },
  filaResumen: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  detalleTexto: {
    fontSize: 14,
    color: Colors.text.secondary,
    fontWeight: '500',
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
