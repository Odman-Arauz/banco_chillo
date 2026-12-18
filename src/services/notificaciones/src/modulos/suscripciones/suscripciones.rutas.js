import { Router } from 'express';
import { suscripcionPushEsquema } from './suscripciones.esquemas.js';

export function crearRutasSuscripciones(repositorio) {
  const rutas = Router();

  // POST /api/v1/notificaciones/suscribir-push → 201 si es nueva, 200 si el endpoint ya existía (idempotente)
  rutas.post('/', async (req, res) => {
    const { endpoint, keys } = suscripcionPushEsquema.parse(req.body);
    const esNueva = await repositorio.registrar({
      usuarioId: req.usuario.id,
      endpoint,
      p256dh: keys.p256dh,
      auth: keys.auth,
    });
    res.status(esNueva ? 201 : 200).json({ registrada: true });
  });

  return rutas;
}
