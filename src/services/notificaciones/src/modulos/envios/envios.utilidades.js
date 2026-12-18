import { ErrorHttp } from '../../middlewares/errores.js';

/**
 * Reemplaza {{monto}}, {{cuenta}}, {{fecha}} (o cualquier {{nombre}}) por su valor.
 * Función pura. Si falta una variable lanza 400 indicando cuál.
 */
export function renderizarPlantilla(cuerpo, variables = {}) {
  // Se usa una función como reemplazo para que un "$" del texto (ej. "${{monto}}") no se interprete como patrón.
  return cuerpo.replace(/\{\{\s*(\w+)\s*\}\}/g, (_coincidencia, nombre) => {
    const valor = variables[nombre];
    if (valor === undefined || valor === null || String(valor) === '') {
      throw new ErrorHttp(400, 'Datos inválidos', `Falta la variable '${nombre}' de la plantilla.`, {
        errores: { [`variables.${nombre}`]: ['La variable es obligatoria.'] },
      });
    }
    return String(valor);
  });
}

/** socio.demo@bancochillo.test → s***@bancochillo.test · 0991234567 → 099****567 */
export function enmascararDestino(destino) {
  const texto = String(destino);
  const arroba = texto.indexOf('@');
  if (arroba > 0) return `${texto[0]}***${texto.slice(arroba)}`;
  if (texto.length < 7) return '*'.repeat(texto.length);
  return `${texto.slice(0, 3)}${'*'.repeat(texto.length - 6)}${texto.slice(-3)}`;
}
