export const crearRepositorioSuscripciones = (pool) => ({
  /** Devuelve true si la suscripción es nueva y false si el endpoint ya estaba registrado. */
  async registrar({ usuarioId, endpoint, p256dh, auth }) {
    const { rowCount } = await pool.query(
      `INSERT INTO notificaciones_bc.suscripciones_push (usuario_id, endpoint, clave_p256dh, clave_auth)
       VALUES ($1, $2, $3, $4) ON CONFLICT (endpoint) DO NOTHING`,
      [usuarioId, endpoint, p256dh, auth],
    );
    return rowCount > 0;
  },
});
