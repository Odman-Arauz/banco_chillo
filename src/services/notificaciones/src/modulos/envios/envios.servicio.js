import { ErrorHttp } from '../../middlewares/errores.js';
import { enmascararDestino, renderizarPlantilla } from './envios.utilidades.js';

/**
 * Lógica del envío. Recibe sus dependencias por parámetro para probarla sin base de datos ni red.
 */
export function crearServicioEnvios({ repositorios, canales }) {
  return {
    /** Envía (simulado) por cada canal habilitado del usuario y registra una fila por canal. */
    async enviarPrueba({ usuarioId, plantillaCodigo, variables }) {
      const activas = await repositorios.plantillas.listar({ incluirInactivas: false });
      const plantilla = activas.find((p) => p.codigo === plantillaCodigo);
      if (!plantilla) {
        throw new ErrorHttp(404, 'Recurso no encontrado', `La plantilla activa '${plantillaCodigo}' no existe.`);
      }

      // Si falta una variable se lanza 400 antes de enviar o registrar nada.
      const asunto = renderizarPlantilla(plantilla.asunto, variables);
      const cuerpo = renderizarPlantilla(plantilla.cuerpo, variables);

      const habilitadas = (await repositorios.preferencias.listar(usuarioId)).filter((p) => p.habilitado);
      const registros = [];

      for (const preferencia of habilitadas) {
        let estado = 'ENVIADO';
        let detalleError = null;
        try {
          if (!preferencia.destino) throw new Error('El canal no tiene un destino configurado.');
          const canal = canales[preferencia.canal];
          if (!canal) throw new Error(`No hay un canal configurado para ${preferencia.canal}.`);
          await canal.enviar(preferencia.destino, asunto, cuerpo);
        } catch (error) {
          estado = 'FALLIDO';
          detalleError = error.message;
        }
        registros.push(
          await repositorios.envios.registrar({
            usuarioId,
            plantillaCodigo,
            canal: preferencia.canal,
            destinoEnmascarado: preferencia.destino ? enmascararDestino(preferencia.destino) : '(sin destino)',
            estado,
            detalleError,
          }),
        );
      }
      return registros;
    },

    listarHistorial: ({ usuarioId }) => repositorios.envios.listar({ usuarioId }),
  };
}
