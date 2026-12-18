import assert from 'node:assert/strict';
import { beforeEach, describe, it } from 'node:test';
import request from 'supertest';
import { crearApp } from '../src/app.js';
import { crearCanalesConsola } from '../src/modulos/envios/canales.js';
import { enmascararDestino, renderizarPlantilla } from '../src/modulos/envios/envios.utilidades.js';
import { config, enviosEnMemoria, plantillasEnMemoria, preferenciasEnMemoria, tokenCon } from './ayudas.js';

const SOCIO = '11111111-1111-4111-8111-111111111111';

describe('renderizarPlantilla', () => {
  it('reemplaza todas las variables y conserva el signo $', () => {
    const texto = renderizarPlantilla('Depósito de ${{monto}} en {{cuenta}} el {{fecha}}.', {
      monto: '25.00',
      cuenta: '0001',
      fecha: '2026-12-17',
    });
    assert.equal(texto, 'Depósito de $25.00 en 0001 el 2026-12-17.');
  });

  it('acepta números como valor', () => {
    assert.equal(renderizarPlantilla('Monto {{monto}}', { monto: 10.5 }), 'Monto 10.5');
  });

  it('si falta una variable lanza 400 y dice cuál', () => {
    assert.throws(
      () => renderizarPlantilla('Depósito de {{monto}} en {{cuenta}}', { monto: '5.00' }),
      (error) => error.estado === 400 && error.message.includes("'cuenta'"),
    );
  });
});

describe('enmascararDestino', () => {
  it('enmascara un correo', () => assert.equal(enmascararDestino('socio.demo@bancochillo.test'), 's***@bancochillo.test'));
  it('enmascara un celular', () => assert.equal(enmascararDestino('0991234567'), '099****567'));
  it('enmascara todo un texto muy corto', () => assert.equal(enmascararDestino('123'), '***'));
});

describe('/api/v1/notificaciones/envios', () => {
  let app;
  let envios;
  let log;
  const admin = `Bearer ${tokenCon('ROLE_ADMIN')}`;
  const plantillas = [
    { id: 1, codigo: 'DEPOSITO_REALIZADO', canal: 'EMAIL', asunto: 'Depósito recibido', cuerpo: 'Banco Chillo le informa: depósito de ${{monto}} en su cuenta terminada en {{cuenta}} el {{fecha}}.', activa: true },
    { id: 2, codigo: 'ANTIGUA', canal: 'SMS', asunto: 'Antigua', cuerpo: 'Texto {{monto}}', activa: false },
  ];
  const variables = { monto: '25.00', cuenta: '0001', fecha: '2026-12-17' };

  const crear = (preferenciasIniciales) => {
    envios = enviosEnMemoria();
    log = [];
    app = crearApp({
      config,
      repositorios: {
        plantillas: plantillasEnMemoria(plantillas),
        preferencias: preferenciasEnMemoria(preferenciasIniciales),
        envios,
      },
      canales: crearCanalesConsola((linea) => log.push(linea)),
    });
  };

  const enviarPrueba = (cuerpo, auth = admin) =>
    request(app).post('/api/v1/notificaciones/envios/prueba').set('Authorization', auth).send(cuerpo);

  beforeEach(() => {
    crear([
      { usuarioId: SOCIO, canal: 'EMAIL', habilitado: true, destino: 'socio.demo@bancochillo.test' },
      { usuarioId: SOCIO, canal: 'SMS', habilitado: false, destino: '0991234567' },
    ]);
  });

  it('solo un administrador puede enviar (403 para un cajero)', async () => {
    const res = await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'DEPOSITO_REALIZADO', variables }, `Bearer ${tokenCon('ROLE_CAJERO')}`);
    assert.equal(res.status, 403);
  });

  it('envía solo por el canal habilitado, escribe en el log y registra el destino enmascarado', async () => {
    const res = await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'DEPOSITO_REALIZADO', variables });
    assert.equal(res.status, 201);
    assert.equal(res.body.envios.length, 1);
    assert.equal(envios.filas[0].estado, 'ENVIADO');
    assert.equal(envios.filas[0].destinoEnmascarado, 's***@bancochillo.test');
    assert.equal(log.length, 1);
    assert.ok(log[0].includes('depósito de $25.00'));
    assert.ok(!log[0].includes('socio.demo@'), 'el log no debe mostrar el correo completo');
  });

  it('con 2 canales habilitados registra 2 filas', async () => {
    crear([
      { usuarioId: SOCIO, canal: 'EMAIL', habilitado: true, destino: 'socio.demo@bancochillo.test' },
      { usuarioId: SOCIO, canal: 'SMS', habilitado: true, destino: '0991234567' },
    ]);
    const res = await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'DEPOSITO_REALIZADO', variables });
    assert.equal(res.status, 201);
    assert.equal(envios.filas.length, 2);
    assert.deepEqual(envios.filas.map((f) => f.canal).sort(), ['EMAIL', 'SMS']);
    assert.equal(envios.filas.find((f) => f.canal === 'SMS').destinoEnmascarado, '099****567');
  });

  it('un canal que falla queda FALLIDO y no impide los demás', async () => {
    crear([
      { usuarioId: SOCIO, canal: 'EMAIL', habilitado: true, destino: 'socio.demo@bancochillo.test' },
      { usuarioId: SOCIO, canal: 'PUSH', habilitado: true, destino: null },
    ]);
    await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'DEPOSITO_REALIZADO', variables });
    assert.equal(envios.filas.find((f) => f.canal === 'EMAIL').estado, 'ENVIADO');
    const push = envios.filas.find((f) => f.canal === 'PUSH');
    assert.equal(push.estado, 'FALLIDO');
    assert.ok(push.detalleError);
  });

  it('una variable faltante responde 400 y no registra nada', async () => {
    const res = await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'DEPOSITO_REALIZADO', variables: { monto: '25.00' } });
    assert.equal(res.status, 400);
    assert.ok(res.body.detail.includes('cuenta'));
    assert.equal(envios.filas.length, 0);
  });

  it('una plantilla inexistente o inactiva responde 404', async () => {
    const inexistente = await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'NO_EXISTE', variables });
    assert.equal(inexistente.status, 404);
    const inactiva = await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'ANTIGUA', variables });
    assert.equal(inactiva.status, 404);
  });

  it('un usuarioId que no es UUID responde 400', async () => {
    const res = await enviarPrueba({ usuarioId: 'abc', plantillaCodigo: 'DEPOSITO_REALIZADO', variables });
    assert.equal(res.status, 400);
  });

  it('el historial lo ve un administrador y se puede filtrar por usuario', async () => {
    await enviarPrueba({ usuarioId: SOCIO, plantillaCodigo: 'DEPOSITO_REALIZADO', variables });
    const todos = await request(app).get('/api/v1/notificaciones/envios').set('Authorization', admin);
    assert.equal(todos.status, 200);
    assert.equal(todos.body.length, 1);

    const otro = await request(app)
      .get('/api/v1/notificaciones/envios?usuarioId=22222222-2222-4222-8222-222222222222')
      .set('Authorization', admin);
    assert.equal(otro.body.length, 0);

    const prohibido = await request(app).get('/api/v1/notificaciones/envios').set('Authorization', `Bearer ${tokenCon('ROLE_SOCIO')}`);
    assert.equal(prohibido.status, 403);
  });
});
