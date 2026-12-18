import jwt from 'jsonwebtoken';

// Ayudas compartidas por las pruebas de preferencias, suscripciones y envíos (sin base de datos).

export const config = {
  esProduccion: true,
  corsOrigenes: ['http://localhost:8081'],
  jwt: { secreto: 'test_secreto_de_pruebas_con_mas_de_32_caracteres', emisor: 'BancoChillo.Auth', audiencia: 'BancoChillo.Clientes' },
};

export const tokenCon = (rol, id = 'usuario-prueba') =>
  jwt.sign({ sub: id, role: rol }, config.jwt.secreto, {
    issuer: config.jwt.emisor,
    audience: config.jwt.audiencia,
    expiresIn: '5m',
  });

export const preferenciasEnMemoria = (inicial = []) => {
  const filas = [...inicial]; // { usuarioId, canal, habilitado, destino }
  return {
    listar: async (usuarioId) => filas.filter((f) => f.usuarioId === usuarioId).map(({ canal, habilitado, destino }) => ({ canal, habilitado, destino })),
    guardar: async (usuarioId, items) => {
      for (const item of items) {
        const existente = filas.find((f) => f.usuarioId === usuarioId && f.canal === item.canal);
        if (existente) Object.assign(existente, item);
        else filas.push({ usuarioId, ...item });
      }
    },
  };
};

export const enviosEnMemoria = () => {
  const filas = [];
  return {
    filas,
    registrar: async (datos) => {
      const fila = { id: String(filas.length + 1), ...datos };
      filas.push(fila);
      return fila;
    },
    listar: async ({ usuarioId }) => filas.filter((f) => !usuarioId || f.usuarioId === usuarioId),
  };
};

export const plantillasEnMemoria = (plantillas) => ({
  listar: async ({ incluirInactivas }) => plantillas.filter((p) => incluirInactivas || p.activa),
});
