import { Router } from 'express';
import { actualizarPreferenciasEsquema, CANALES } from './preferencias.esquemas.js';

// Si el socio no ha configurado un canal, se devuelve apagado y sin destino.
const conValoresPorDefecto = (guardadas) =>
  CANALES.map((canal) => guardadas.find((p) => p.canal === canal) ?? { canal, habilitado: false, destino: null });

/** Preferencias de notificación del usuario autenticado (siempre las suyas: sale del token). */
export function crearRutasPreferencias(repositorio) {
  const rutas = Router();

  // GET /api/v1/notificaciones/preferencias
  rutas.get('/', async (req, res) => {
    res.json(conValoresPorDefecto(await repositorio.listar(req.usuario.id)));
  });

  // PUT /api/v1/notificaciones/preferencias   cuerpo: [{ canal, habilitado, destino }]
  rutas.put('/', async (req, res) => {
    const items = actualizarPreferenciasEsquema.parse(req.body);
    await repositorio.guardar(req.usuario.id, items);
    res.json(conValoresPorDefecto(await repositorio.listar(req.usuario.id)));
  });

  return rutas;
}
