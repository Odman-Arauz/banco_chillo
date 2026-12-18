using System.Text.Json.Serialization;
using BancoChillo.Auditoria.Domain.Registros;
using MediatR;

namespace BancoChillo.Auditoria.Application.Registros.Consultas;

public sealed record VerificarIntegridadConsulta : IRequest<ResultadoIntegridadDto>;

public sealed record ResultadoIntegridadDto(
    bool Integra,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? PrimerIdAlterado = null,
    long RegistrosRevisados = 0);

public sealed class VerificarIntegridadHandler(IRegistroAuditoriaRepositorio repositorio)
    : IRequestHandler<VerificarIntegridadConsulta, ResultadoIntegridadDto>
{
    private const int TamanioLote = 1000;

    public async Task<ResultadoIntegridadDto> Handle(VerificarIntegridadConsulta consulta, CancellationToken ct)
    {
        var hashAnteriorEsperado = CalculadorHashIntegridad.HashGenesis;
        var ultimoId = 0L;
        var registrosRevisados = 0L;

        while (true)
        {
            var lote = await repositorio.ObtenerLoteCadenaAsync(ultimoId, TamanioLote, ct);
            if (lote.Count == 0)
            {
                break;
            }

            foreach (var registro in lote)
            {
                registrosRevisados++;
                var hashAnteriorRegistrado = string.IsNullOrWhiteSpace(registro.HashAnterior)
                    ? CalculadorHashIntegridad.HashGenesis
                    : registro.HashAnterior.Trim().ToLowerInvariant();

                if (!string.Equals(hashAnteriorRegistrado, hashAnteriorEsperado, StringComparison.Ordinal))
                {
                    return new ResultadoIntegridadDto(false, registro.Id, registrosRevisados);
                }

                var hashCalculado = CalculadorHashIntegridad.Calcular(hashAnteriorEsperado, registro);
                var hashAlmacenado = registro.HashIntegridad.Trim().ToLowerInvariant();

                if (!string.Equals(hashAlmacenado, hashCalculado, StringComparison.Ordinal))
                {
                    return new ResultadoIntegridadDto(false, registro.Id, registrosRevisados);
                }

                hashAnteriorEsperado = hashCalculado;
                ultimoId = registro.Id;
            }
        }

        return new ResultadoIntegridadDto(true, RegistrosRevisados: registrosRevisados);
    }
}
