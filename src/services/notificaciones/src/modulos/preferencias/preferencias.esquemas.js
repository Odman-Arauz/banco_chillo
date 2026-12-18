import { z } from 'zod';

const CANALES = ['EMAIL', 'SMS', 'PUSH'];
const CORREO = z.email().max(150);
const CELULAR = z.string().regex(/^09\d{8}$/);

// Una preferencia de un canal. Para EMAIL y SMS el destino debe tener el formato correcto
// y es obligatorio cuando el canal está habilitado.
const preferenciaEsquema = z
  .object({
    canal: z.enum(CANALES, { message: 'El canal debe ser EMAIL, SMS o PUSH.' }),
    habilitado: z.boolean({ message: 'habilitado debe ser verdadero o falso.' }),
    destino: z
      .string()
      .trim()
      .max(150)
      .nullish()
      .transform((valor) => valor || null),
  })
  .superRefine((item, ctx) => {
    const reglas = {
      EMAIL: { esquema: CORREO, mensaje: 'El correo no es válido.', faltante: 'El correo es obligatorio para habilitar EMAIL.' },
      SMS: { esquema: CELULAR, mensaje: 'El celular debe tener el formato 09XXXXXXXX.', faltante: 'El celular es obligatorio para habilitar SMS.' },
    };
    const regla = reglas[item.canal];
    if (!regla) return;
    if (item.destino === null) {
      if (item.habilitado) ctx.addIssue({ code: 'custom', path: ['destino'], message: regla.faltante });
      return;
    }
    if (!regla.esquema.safeParse(item.destino).success) {
      ctx.addIssue({ code: 'custom', path: ['destino'], message: regla.mensaje });
    }
  });

export const actualizarPreferenciasEsquema = z
  .array(preferenciaEsquema)
  .min(1, 'Envíe al menos un canal.')
  .max(3)
  .refine((items) => new Set(items.map((i) => i.canal)).size === items.length, 'No repita canales.');

export { CANALES };
