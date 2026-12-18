using System.Security.Cryptography;
using System.Text.Json;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Transacciones.Application.Transferencias;
using BancoChillo.Transacciones.Domain.Entities;
using BancoChillo.Transacciones.Domain.Enums;
using BancoChillo.Transacciones.Domain.Repositories;
using FluentValidation;
using MediatR;

namespace BancoChillo.Transacciones.Application.Transferencias.Comandos;

public sealed record RealizarTransferenciaComando(
    Guid ClaveIdempotencia,
    string CuentaOrigen,
    string CuentaDestino,
    string Tipo,
    decimal Monto,
    string Concepto,
    Guid SolicitadoPor,
    Guid CorrelacionId,
    string? IpOrigen) : IRequest<ResultadoSolicitudTransferencia>;

public sealed class RealizarTransferenciaValidador : AbstractValidator<RealizarTransferenciaComando>
{
    private const decimal MontoMaximo = 999999999999.99m;

    public RealizarTransferenciaValidador()
    {
        RuleFor(x => x.ClaveIdempotencia).NotEmpty();
        RuleFor(x => x.CuentaOrigen).NotEmpty().MaximumLength(20);
        RuleFor(x => x.CuentaDestino).NotEmpty().MaximumLength(20);
        RuleFor(x => x.CuentaDestino)
            .NotEqual(x => x.CuentaOrigen)
            .WithMessage("Las cuentas de origen y destino deben ser diferentes.");
        RuleFor(x => x.Tipo)
            .Must(tipo => tipo is "INTERNA" or "INTERBANCARIA")
            .WithMessage("El tipo debe ser INTERNA o INTERBANCARIA.");
        RuleFor(x => x.Monto)
            .Must(EsMontoValido)
            .WithMessage("El monto debe ser positivo y tener como máximo dos decimales.");
        RuleFor(x => x.Concepto).NotEmpty().MaximumLength(250);
        RuleFor(x => x.SolicitadoPor).NotEmpty();
        RuleFor(x => x.CorrelacionId).NotEmpty();
    }

    private static bool EsMontoValido(decimal monto)
    {
        var escala = (decimal.GetBits(monto)[3] >> 16) & 0xFF;
        return monto > 0m && monto <= MontoMaximo && escala <= 2;
    }
}

public sealed class RealizarTransferenciaHandler(
    ITransferenciaRepositorio transferencias,
    IClienteCuentas clienteCuentas)
    : IRequestHandler<RealizarTransferenciaComando, ResultadoSolicitudTransferencia>
{
    private const string Endpoint = "/api/v1/transacciones/transferencias";
    private const string TipoEvento = "transacciones.transferencia.completada";
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    public async Task<ResultadoSolicitudTransferencia> Handle(
        RealizarTransferenciaComando comando,
        CancellationToken ct)
    {
        var hash = CalcularHash(comando);
        var claveExistente = await transferencias.ObtenerClaveAsync(comando.ClaveIdempotencia, ct);
        if (claveExistente is not null)
        {
            return RecuperarRespuesta(claveExistente, hash);
        }

        if (comando.Tipo == "INTERBANCARIA")
        {
            throw new ExcepcionDominio("Disponible próximamente.");
        }

        var cuentaOrigen = await clienteCuentas.ObtenerCuentaAsync(
            comando.CuentaOrigen,
            comando.CorrelacionId,
            ct);
        if (cuentaOrigen.SocioUsuarioId != comando.SolicitadoPor)
        {
            throw new ExcepcionUsuarioSinPermiso("La cuenta de origen no pertenece al usuario autenticado.");
        }

        var idOperacionOrigen = DerivarIdOperacion(comando.ClaveIdempotencia);
        var resultadoCuentas = await clienteCuentas.TransferirInternamenteAsync(
            new SolicitudTransferenciaInternaCuentas(
                comando.CuentaOrigen,
                comando.CuentaDestino,
                comando.Monto,
                idOperacionOrigen),
            comando.CorrelacionId,
            ct);

        var ahora = DateTimeOffset.UtcNow;
        var estado = resultadoCuentas.EsRechazada
            ? EstadoTransferencia.Rechazada
            : EstadoTransferencia.Completada;
        var transferencia = Transferencia.Crear(
            comando.ClaveIdempotencia,
            comando.CuentaOrigen,
            comando.CuentaDestino,
            comando.Tipo,
            comando.Monto,
            comando.Concepto,
            estado,
            resultadoCuentas.MotivoRechazo,
            comando.SolicitadoPor,
            ahora);
        var respuesta = new TransferenciaRespuestaDto(
            transferencia.Id,
            transferencia.Tipo,
            transferencia.Monto,
            transferencia.Concepto,
            estado == EstadoTransferencia.Completada ? "COMPLETADA" : "RECHAZADA",
            transferencia.MotivoRechazo,
            transferencia.FechaCreacion,
            resultadoCuentas.MovimientoDebitoId,
            resultadoCuentas.MovimientoCreditoId,
            resultadoCuentas.SaldoOrigen,
            resultadoCuentas.SaldoDestino);
        var codigoHttp = estado == EstadoTransferencia.Completada ? 201 : 422;
        var jsonRespuesta = JsonSerializer.Serialize(respuesta, OpcionesJson);
        var clave = ClaveIdempotencia.Crear(
            comando.ClaveIdempotencia,
            Endpoint,
            hash,
            codigoHttp,
            jsonRespuesta,
            ahora);
        var evento = estado == EstadoTransferencia.Completada
            ? CrearEvento(transferencia, resultadoCuentas, idOperacionOrigen, comando)
            : null;

        if (await transferencias.GuardarResultadoAsync(transferencia, clave, evento, ct))
        {
            return new ResultadoSolicitudTransferencia(codigoHttp, respuesta);
        }

        var clavePersistida = await transferencias.ObtenerClaveAsync(comando.ClaveIdempotencia, ct)
                              ?? throw new InvalidOperationException(
                                  "No se encontró la clave idempotente después de detectar un duplicado.");
        return RecuperarRespuesta(clavePersistida, hash);
    }

    private static ResultadoSolicitudTransferencia RecuperarRespuesta(
        ClaveIdempotencia clave,
        string hash)
    {
        if (!string.Equals(clave.HashPeticion, hash, StringComparison.Ordinal))
        {
            throw new ExcepcionConflicto("La Idempotency-Key ya fue usada con datos distintos.");
        }

        var respuesta = JsonSerializer.Deserialize<TransferenciaRespuestaDto>(
                            clave.CuerpoRespuesta,
                            OpcionesJson)
                        ?? throw new InvalidOperationException(
                            "La respuesta idempotente persistida no tiene un formato válido.");
        return new ResultadoSolicitudTransferencia(clave.CodigoRespuesta, respuesta);
    }

    private static string CalcularHash(RealizarTransferenciaComando comando)
    {
        var contenido = JsonSerializer.SerializeToUtf8Bytes(
            new
            {
                comando.CuentaOrigen,
                comando.CuentaDestino,
                comando.Tipo,
                comando.Monto,
                comando.Concepto,
                comando.SolicitadoPor,
            },
            OpcionesJson);
        return Convert.ToHexString(SHA256.HashData(contenido));
    }

    private static Guid DerivarIdOperacion(Guid clave)
    {
        var hash = SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"transacciones.transferencias:{clave:D}"));
        return new Guid(hash.AsSpan(0, 16));
    }

    private static EventoOutbox CrearEvento(
        Transferencia transferencia,
        ResultadoTransferenciaCuentas resultado,
        Guid idOperacionOrigen,
        RealizarTransferenciaComando comando)
    {
        var datos = JsonSerializer.Serialize(
            new
            {
                operacionId = transferencia.Id,
                idOperacionOrigen,
                monto = transferencia.Monto,
                cuentaOrigen = OcultarCuenta(transferencia.CuentaOrigen),
                cuentaDestino = OcultarCuenta(transferencia.CuentaDestino),
                socioUsuarioIdOrigen = resultado.SocioUsuarioIdOrigen,
                socioUsuarioIdDestino = resultado.SocioUsuarioIdDestino,
            },
            OpcionesJson);
        return EventoOutbox.Crear(
            TipoEvento,
            transferencia.FechaCreacion,
            comando.SolicitadoPor,
            "transacciones",
            comando.IpOrigen,
            comando.CorrelacionId,
            datos);
    }

    private static string OcultarCuenta(string numero) =>
        new string('*', Math.Max(0, numero.Length - 4)) + numero[^Math.Min(4, numero.Length)..];
}
