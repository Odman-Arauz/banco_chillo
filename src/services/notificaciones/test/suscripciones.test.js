import assert from 'node:assert/strict';
import { beforeEach, describe, it } from 'node:test';
import request from 'supertest';
import { crearApp } from '../src/app.js';
import { config, tokenCon } from './ayudas.js';

const suscripcionValida = {
  endpoint: 'https://fcm.googleapis.com/fcm/send/abc123',
  keys: { p256dh: 'test_clave_p256dh_de_prueba', auth: 'test_clave_auth_de_prueba' },
};

describe('POST /api/v1/notificaciones/suscribir-push', () => {
  let app;
  const auth = `Bearer ${tokenCon('ROLE_SOCIO')}`;

  beforeEach(() => {
    const endpoints = new Set();
    const suscripciones = {
      registrar: async ({ endpoint }) => {
        const esNueva = !endpoints.has(endpoint);
        endpoints.add(endpoint);
        return esNueva;
      },
    };
    app = crearApp({ config, repositorios: { suscripciones } });
  });

  it('una suscripción nueva responde 201', async () => {
    const res = await request(app).post('/api/v1/notificaciones/suscribir-push').set('Authorization', auth).send(suscripcionValida);
    assert.equal(res.status, 201);
  });

  it('repetir la misma suscripción responde 200 (idempotente)', async () => {
    await request(app).post('/api/v1/notificaciones/suscribir-push').set('Authorization', auth).send(suscripcionValida);
    const res = await request(app).post('/api/v1/notificaciones/suscribir-push').set('Authorization', auth).send(suscripcionValida);
    assert.equal(res.status, 200);
  });

  it('rechaza un endpoint que no es https con 400', async () => {
    const res = await request(app)
      .post('/api/v1/notificaciones/suscribir-push')
      .set('Authorization', auth)
      .send({ ...suscripcionValida, endpoint: 'http://inseguro.test/x' });
    assert.equal(res.status, 400);
  });

  it('rechaza una suscripción sin claves con 400', async () => {
    const res = await request(app)
      .post('/api/v1/notificaciones/suscribir-push')
      .set('Authorization', auth)
      .send({ endpoint: suscripcionValida.endpoint });
    assert.equal(res.status, 400);
  });
});
