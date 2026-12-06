using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Application;
using FluentValidation;
using MediatR;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record RegistrarUsuarioComando(
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string? Telefono,
    string Clave,
    string CodigoRol) : IRequest<UsuarioRegistradoDto>;

public sealed record UsuarioRegistradoDto(
    Guid Id,
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Estado,
    IReadOnlyList<string> Roles)
{
    public static UsuarioRegistradoDto DesdeEntidad(Usuario usuario) =>
        new(
            usuario.Id,
            usuario.Identificacion.Valor,
            usuario.Nombres,
            usuario.Apellidos,
            usuario.Correo,
            usuario.Estado,
            usuario.Roles.Select(r => r.Codigo).ToList());
}

public sealed class RegistrarUsuarioValidador : AbstractValidator<RegistrarUsuarioComando>
{
    public RegistrarUsuarioValidador()
    {
        RuleFor(x => x.Identificacion)
            .NotEmpty().WithMessage("La identificación es obligatoria.")
            .MaximumLength(13);

        RuleFor(x => x.Nombres)
            .NotEmpty().WithMessage("Los nombres son obligatorios.")
            .MaximumLength(150);

        RuleFor(x => x.Apellidos)
            .NotEmpty().WithMessage("Los apellidos son obligatorios.")
            .MaximumLength(150);

        RuleFor(x => x.Correo)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no tiene un formato válido.")
            .MaximumLength(150);

        RuleFor(x => x.Telefono)
            .Matches(@"^0\d{8,9}$").WithMessage("El teléfono debe tener 9 o 10 dígitos y empezar con 0.")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefono));

        RuleFor(x => x.Clave)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .Matches(@"[A-Z]").WithMessage("La contraseña debe incluir al menos una letra mayúscula.")
            .Matches(@"[0-9]").WithMessage("La contraseña debe incluir al menos un número.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("La contraseña debe incluir al menos un símbolo.");

        RuleFor(x => x.CodigoRol)
            .NotEmpty().WithMessage("El rol es obligatorio.")
            .MaximumLength(50);
    }
}

public sealed class RegistrarUsuarioHandler(
    IUsuarioRepositorio repositorio,
    IHashContrasena hashContrasena,
    TimeProvider? reloj = null) : IRequestHandler<RegistrarUsuarioComando, UsuarioRegistradoDto>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public async Task<UsuarioRegistradoDto> Handle(RegistrarUsuarioComando comando, CancellationToken ct)
    {
        var identificacion = Identificacion.Crear(comando.Identificacion);
        var correo = comando.Correo.Trim().ToLowerInvariant();
        var codigoRol = comando.CodigoRol.Trim().ToUpperInvariant();

        if (await repositorio.ExisteIdentificacionAsync(identificacion.Valor, ct))
        {
            throw new ExcepcionConflicto("Ya existe un usuario registrado con esa identificación.");
        }

        if (await repositorio.ExisteCorreoAsync(correo, ct))
        {
            throw new ExcepcionConflicto("Ya existe un usuario registrado con ese correo electrónico.");
        }

        var rol = await repositorio.ObtenerRolPorCodigoAsync(codigoRol, ct)
                  ?? throw new ExcepcionNoEncontrado("Rol", codigoRol);

        var hash = hashContrasena.Hash(comando.Clave);
        var usuario = Usuario.Crear(
            identificacion,
            comando.Nombres,
            comando.Apellidos,
            correo,
            comando.Telefono,
            hash,
            _reloj.GetUtcNow());

        usuario.AsignarRol(rol);
        repositorio.Agregar(usuario);
        await repositorio.GuardarCambiosAsync(ct);

        return UsuarioRegistradoDto.DesdeEntidad(usuario);
    }
}
