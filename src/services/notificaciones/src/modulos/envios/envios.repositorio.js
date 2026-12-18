const COLUMNAS = `id, evento_id AS "eventoId", usuario_id AS "usuarioId", plantilla_codigo AS "plantillaCodigo",
  canal, destino_enmascarado AS "destinoEnmascarado", estado, detalle_error AS "detalleError", creado_en AS "creadoEn"`;

export const crearRepositorioEnvios = (pool) => ({
  // Solo INSERT: la tabla es append-only (un reintento es otra fila).
  async registrar({ eventoId = null, usuarioId, plantillaCodigo, canal, destinoEnmascarado, estado, detalleError = null }) {
    const { rows } = await pool.query(
      `INSERT INTO notificaciones_bc.envios
         (evento_id, usuario_id, plantilla_codigo, canal, destino_enmascarado, estado, detalle_error)
       VALUES ($1, $2, $3, $4, $5, $6, $7) RETURNING ${COLUMNAS}`,
      [eventoId, usuarioId, plantillaCodigo, canal, destinoEnmascarado, estado, detalleError],
    );
    return rows[0];
  },

  async listar({ usuarioId = null }) {
    const { rows } = await pool.query(
      `SELECT ${COLUMNAS} FROM notificaciones_bc.envios
       WHERE ($1::uuid IS NULL OR usuario_id = $1::uuid)
       ORDER BY creado_en DESC LIMIT 200`,
      [usuarioId],
    );
    return rows;
  },
});
