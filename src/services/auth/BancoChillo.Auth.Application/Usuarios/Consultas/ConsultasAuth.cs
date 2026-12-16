using BancoChillo.Auth.Application.Servicios;
using BancoChillo.BuildingBlocks.Application;
using FluentValidation;
using MediatR;

namespace BancoChillo.Auth.Application.Usuarios.Consultas;

public sealed record ResultadoPaginado<T>(
    IReadOnlyList<T> Datos,
    int Pagina,
    int Tamanio,
    int Total);

public sealed record UsuarioResumenDto(
    Guid Id,
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Estado,
    bool MfaHabilitado,
    IReadOnlyList<string> Roles);

public sealed record UsuarioDetalleDto(
    Guid Id,
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string? Telefono,
    string Estado,
    bool MfaHabilitado,
    int IntentosFallidos,
    DateTimeOffset? BloqueadoHasta,
    DateTimeOffset? UltimoAcceso,
    DateTimeOffset CreadoEn,
    IReadOnlyList<string> Roles);

public sealed record RolDto(int Id, string Codigo, string Nombre, string? Descripcion);

public sealed record IntentoAccesoDto(
    long Id,
    Guid? UsuarioId,
    string IdentificacionIngresada,
    bool Exitoso,
    string Motivo,
    string? IpOrigen,
    DateTimeOffset CreadoEn);

public static class FormatoIdentificacion
{
    public static string Enmascarar(string identificacion)
    {
        if (string.IsNullOrEmpty(identificacion))
        {
            return string.Empty;
        }

        if (identificacion.Length <= 4)
        {
            return new string('*', identificacion.Length);
        }

        return identificacion.Length <= 6
            ? $"{identificacion[..2]}****"
            : $"{identificacion[..6]}****";
    }
}

public sealed record ListarUsuariosConsulta(
    string? Busqueda,
    string? Rol,
    string? Estado,
    int Pagina = 1,
    int Tamanio = 20) : IRequest<ResultadoPaginado<UsuarioResumenDto>>;

public sealed class ListarUsuariosValidador : AbstractValidator<ListarUsuariosConsulta>
{
    public ListarUsuariosValidador()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");

        RuleFor(x => x.Tamanio)
            .InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");
    }
}

public sealed class ListarUsuariosHandler(IConsultasAuthRepositorio consultas)
    : IRequestHandler<ListarUsuariosConsulta, ResultadoPaginado<UsuarioResumenDto>>
{
    public Task<ResultadoPaginado<UsuarioResumenDto>> Handle(ListarUsuariosConsulta consulta, CancellationToken ct) =>
        consultas.ListarUsuariosAsync(
            consulta.Busqueda,
            consulta.Rol,
            consulta.Estado,
            consulta.Pagina,
            consulta.Tamanio,
            ct);
}

public sealed record ObtenerUsuarioConsulta(Guid Id) : IRequest<UsuarioDetalleDto>;

public sealed class ObtenerUsuarioHandler(IConsultasAuthRepositorio consultas)
    : IRequestHandler<ObtenerUsuarioConsulta, UsuarioDetalleDto>
{
    public async Task<UsuarioDetalleDto> Handle(ObtenerUsuarioConsulta consulta, CancellationToken ct) =>
        await consultas.ObtenerUsuarioPorIdAsync(consulta.Id, ct)
        ?? throw new ExcepcionNoEncontrado("Usuario", consulta.Id);
}

public sealed record ObtenerMiPerfilConsulta(Guid UsuarioId) : IRequest<UsuarioDetalleDto>;

public sealed class ObtenerMiPerfilHandler(IConsultasAuthRepositorio consultas)
    : IRequestHandler<ObtenerMiPerfilConsulta, UsuarioDetalleDto>
{
    public async Task<UsuarioDetalleDto> Handle(ObtenerMiPerfilConsulta consulta, CancellationToken ct) =>
        await consultas.ObtenerUsuarioPorIdAsync(consulta.UsuarioId, ct)
        ?? throw new ExcepcionNoEncontrado("Usuario", consulta.UsuarioId);
}

public sealed record ListarRolesConsulta : IRequest<IReadOnlyList<RolDto>>;

public sealed class ListarRolesHandler(IConsultasAuthRepositorio consultas)
    : IRequestHandler<ListarRolesConsulta, IReadOnlyList<RolDto>>
{
    public Task<IReadOnlyList<RolDto>> Handle(ListarRolesConsulta consulta, CancellationToken ct) =>
        consultas.ListarRolesAsync(ct);
}

public sealed record ListarIntentosAccesoConsulta(
    Guid UsuarioId,
    int Pagina = 1,
    int Tamanio = 20) : IRequest<ResultadoPaginado<IntentoAccesoDto>>;

public sealed class ListarIntentosAccesoValidador : AbstractValidator<ListarIntentosAccesoConsulta>
{
    public ListarIntentosAccesoValidador()
    {
        RuleFor(x => x.UsuarioId).NotEmpty();
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");
        RuleFor(x => x.Tamanio)
            .InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");
    }
}

public sealed class ListarIntentosAccesoHandler(IConsultasAuthRepositorio consultas)
    : IRequestHandler<ListarIntentosAccesoConsulta, ResultadoPaginado<IntentoAccesoDto>>
{
    public async Task<ResultadoPaginado<IntentoAccesoDto>> Handle(
        ListarIntentosAccesoConsulta consulta,
        CancellationToken ct)
    {
        if (!await consultas.ExisteUsuarioAsync(consulta.UsuarioId, ct))
        {
            throw new ExcepcionNoEncontrado("Usuario", consulta.UsuarioId);
        }

        return await consultas.ListarIntentosAccesoAsync(
            consulta.UsuarioId,
            consulta.Pagina,
            consulta.Tamanio,
            ct);
    }
}
