import { Router } from 'express';
import { autorizar } from '../../middlewares/autenticacion.js';
import { envioPruebaEsquema, historialEsquema } from './envios.esquemas.js';

const ROLES_ADMIN = ['ROLE_SUPERADMIN', 'ROLE_ADMIN'];

export function crearRutasEnvios(servicio) {
  const rutas = Router();

  // POST /api/v1/notificaciones/envios/prueba
  rutas.post('/prueba', autorizar(...ROLES_ADMIN), async (req, res) => {
    const datos = envioPruebaEsquema.parse(req.body);
    res.status(201).json({ envios: await servicio.enviarPrueba(datos) });
  });

  // GET /api/v1/notificaciones/envios?usuarioId=
  rutas.get('/', autorizar(...ROLES_ADMIN), async (req, res) => {
    const { usuarioId } = historialEsquema.parse(req.query);
    res.json(await servicio.listarHistorial({ usuarioId }));
  });

  return rutas;
}
