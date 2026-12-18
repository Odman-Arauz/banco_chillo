import { z } from 'zod';

const uuidEsquema = z.string().regex(/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i, 'Debe ser un UUID válido.');

export const envioPruebaEsquema = z.object({
  usuarioId: uuidEsquema,
  plantillaCodigo: z.string().trim().regex(/^[A-Z_]{3,50}$/, 'Código de plantilla inválido.'),
  variables: z.record(z.string(), z.union([z.string(), z.number()])).default({}),
});

export const historialEsquema = z.object({ usuarioId: uuidEsquema.optional() });
