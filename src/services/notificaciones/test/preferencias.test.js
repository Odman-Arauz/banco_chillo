import assert from 'node:assert/strict';
import { beforeEach, describe, it } from 'node:test';
import request from 'supertest';
import { crearApp } from '../src/app.js';
import { config, preferenciasEnMemoria, tokenCon } from './ayudas.js';

describe('/api/v1/notificaciones/preferencias', () => {
  let app;
  const auth = `Bearer ${tokenCon('ROLE_SOCIO', 'socio-1')}`;

  beforeEach(() => {
    app = crearApp({ config, repositorios: { preferencias: preferenciasEnMemoria() } });
  });

  it('sin token responde 401', async () => {
    const res = await request(app).get('/api/v1/notificaciones/preferencias');
    assert.equal(res.status, 401);
  });

  it('un usuario sin preferencias recibe los 3 canales apagados', async () => {
    const res = await request(app).get('/api/v1/notificaciones/preferencias').set('Authorization', auth);
    assert.equal(res.status, 200);
    assert.deepEqual(res.body.map((p) => p.canal), ['EMAIL', 'SMS', 'PUSH']);
    assert.ok(res.body.every((p) => p.habilitado === false && p.destino === null));
  });

  it('guarda y devuelve las preferencias propias', async () => {
    const put = await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'EMAIL', habilitado: true, destino: 'socio.demo@bancochillo.test' }]);
    assert.equal(put.status, 200);

    const get = await request(app).get('/api/v1/notificaciones/preferencias').set('Authorization', auth);
    const email = get.body.find((p) => p.canal === 'EMAIL');
    assert.equal(email.habilitado, true);
    assert.equal(email.destino, 'socio.demo@bancochillo.test');
    assert.equal(get.body.length, 3);
  });

  it('no mezcla las preferencias de otro usuario', async () => {
    await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'SMS', habilitado: true, destino: '0991234567' }]);
    const otro = await request(app)
      .get('/api/v1/notificaciones/preferencias')
      .set('Authorization', `Bearer ${tokenCon('ROLE_SOCIO', 'socio-2')}`);
    assert.ok(otro.body.every((p) => p.habilitado === false));
  });

  it('PUT con correo inválido responde 400 indicando el campo', async () => {
    const res = await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'EMAIL', habilitado: true, destino: 'no-es-un-correo' }]);
    assert.equal(res.status, 400);
    assert.ok(res.body.errores['0.destino']);
  });

  it('PUT con celular inválido responde 400', async () => {
    const res = await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'SMS', habilitado: true, destino: '123' }]);
    assert.equal(res.status, 400);
  });

  it('PUT con un canal habilitado y sin destino responde 400', async () => {
    const res = await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'SMS', habilitado: true }]);
    assert.equal(res.status, 400);
  });

  it('PUT con canal desconocido o repetido responde 400', async () => {
    const desconocido = await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'FAX', habilitado: false }]);
    assert.equal(desconocido.status, 400);

    const repetido = await request(app)
      .put('/api/v1/notificaciones/preferencias')
      .set('Authorization', auth)
      .send([{ canal: 'PUSH', habilitado: true }, { canal: 'PUSH', habilitado: false }]);
    assert.equal(repetido.status, 400);
  });
});
