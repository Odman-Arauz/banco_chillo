import { z } from 'zod';

// Objeto PushSubscription que entrega el navegador (los demás campos, como expirationTime, se ignoran).
export const suscripcionPushEsquema = z.object({
  endpoint: z
    .url()
    .max(2000)
    .refine((valor) => valor.startsWith('https://'), 'El endpoint debe usar https.'),
  keys: z.object({
    p256dh: z.string().min(10).max(255),
    auth: z.string().min(8).max(255),
  }),
});
