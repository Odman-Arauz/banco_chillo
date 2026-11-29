using System.Text.Json.Serialization;
using BancoChillo.Auditoria.Domain.Registros;
using MediatR;

namespace BancoChillo.Auditoria.Application.Registros.Consultas;

public sealed record VerificarIntegridadConsulta : IRequest<ResultadoIntegridadDto>;

public sealed record ResultadoIntegridadDto(
    bool Integra,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? PrimerIdAlterado = null);

public sealed class VerificarIntegridadHandler(IRegistroAuditoriaRepositorio repositorio)
    : IRequestHandler<VerificarIntegridadConsulta, ResultadoIntegridadDto>
{
    public async Task<ResultadoIntegridadDto> Handle(VerificarIntegridadConsulta consulta, CancellationToken ct)
    {
        var cadena = await repositorio.ObtenerCadenaAsync(ct);
        var hashAnteriorEsperado = CalculadorHashIntegridad.HashGenesis;

        foreach (var registro in cadena)
        {
            var hashAnteriorRegistrado = string.IsNullOrWhiteSpace(registro.HashAnterior)
                ? CalculadorHashIntegridad.HashGenesis
                : registro.HashAnterior.Trim().ToLowerInvariant();

            if (!string.Equals(hashAnteriorRegistrado, hashAnteriorEsperado, StringComparison.Ordinal))
            {
                return new ResultadoIntegridadDto(false, registro.Id);
            }

            var hashCalculado = CalculadorHashIntegridad.Calcular(hashAnteriorEsperado, registro);
            var hashAlmacenado = registro.HashIntegridad.Trim().ToLowerInvariant();

            if (!string.Equals(hashAlmacenado, hashCalculado, StringComparison.Ordinal))
            {
                return new ResultadoIntegridadDto(false, registro.Id);
            }

            hashAnteriorEsperado = hashCalculado;
        }

        return new ResultadoIntegridadDto(true);
    }
}
