import { enmascararDestino } from './envios.utilidades.js';

/**
 * Interfaz de canal: un objeto con  enviar(destino, asunto, cuerpo).
 * Esta semana el envío es simulado: solo escribe en el log (semana 9: SMTP y Web Push reales).
 */
export class CanalConsola {
  constructor(nombre, log = console.log) {
    this.nombre = nombre;
    this.log = log;
  }

  async enviar(destino, asunto, cuerpo) {
    // El log nunca muestra el destino completo.
    this.log(`[${this.nombre}] → ${enmascararDestino(destino)} | ${asunto} | ${cuerpo}`);
  }
}

export const crearCanalesConsola = (log) => ({
  EMAIL: new CanalConsola('EMAIL', log),
  SMS: new CanalConsola('SMS', log),
  PUSH: new CanalConsola('PUSH', log),
});
