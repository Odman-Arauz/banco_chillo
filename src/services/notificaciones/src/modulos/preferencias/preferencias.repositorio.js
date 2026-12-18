// SQL parametrizado: nunca concatenar valores del usuario.

export const crearRepositorioPreferencias = (pool) => ({
  async listar(usuarioId) {
    const { rows } = await pool.query(
      `SELECT canal, habilitado, destino
       FROM notificaciones_bc.preferencias WHERE usuario_id = $1 ORDER BY canal`,
      [usuarioId],
    );
    return rows;
  },

  // Una sola sentencia: se guardan todos los canales o ninguno.
  async guardar(usuarioId, items) {
    await pool.query(
      `INSERT INTO notificaciones_bc.preferencias (usuario_id, canal, habilitado, destino)
       SELECT $1::uuid, t.canal, t.habilitado, t.destino
       FROM unnest($2::text[], $3::boolean[], $4::text[]) AS t(canal, habilitado, destino)
       ON CONFLICT (usuario_id, canal)
       DO UPDATE SET habilitado = EXCLUDED.habilitado, destino = EXCLUDED.destino, actualizado_en = NOW()`,
      [usuarioId, items.map((i) => i.canal), items.map((i) => i.habilitado), items.map((i) => i.destino)],
    );
  },
});
