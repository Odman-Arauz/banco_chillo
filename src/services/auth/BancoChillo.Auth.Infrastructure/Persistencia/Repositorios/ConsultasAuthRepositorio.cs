using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Application.Usuarios.Consultas;
using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Consultas de solo lectura sobre auth_bc usando AsNoTracking() y proyección Select sin columnas sensibles.
/// </summary>
public sealed class ConsultasAuthRepositorio(AuthDbContext db) : IConsultasAuthRepositorio
{
    public async Task<ResultadoPaginado<UsuarioResumenDto>> ListarUsuariosAsync(
        string? busqueda,
        string? rol,
        string? estado,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        var query = db.Usuarios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim().ToLowerInvariant();
            var idBuscada = Identificacion.DesdePersistencia(busqueda.Trim());
            query = query.Where(u =>
                u.Nombres.ToLower().Contains(termino) ||
                u.Apellidos.ToLower().Contains(termino) ||
                u.Correo.ToLower().Contains(termino) ||
                u.Identificacion == idBuscada);
        }

        if (!string.IsNullOrWhiteSpace(rol))
        {
            var codigoRol = rol.Trim().ToUpperInvariant();
            query = query.Where(u => u.Roles.Any(r => r.Codigo == codigoRol));
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoFiltro = estado.Trim().ToUpperInvariant();
            query = query.Where(u => u.Estado == estadoFiltro);
        }

        var total = await query.CountAsync(ct);

        var filas = await query
            .OrderBy(u => u.Nombres)
            .ThenBy(u => u.Apellidos)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .Select(u => new
            {
                u.Id,
                Identificacion = u.Identificacion.Valor,
                u.Nombres,
                u.Apellidos,
                u.Correo,
                u.Estado,
                u.MfaHabilitado,
                Roles = u.Roles.Select(r => r.Codigo).ToList(),
            })
            .ToListAsync(ct);

        var datos = filas
            .Select(u => new UsuarioResumenDto(
                u.Id,
                FormatoIdentificacion.Enmascarar(u.Identificacion),
                u.Nombres,
                u.Apellidos,
                u.Correo,
                u.Estado,
                u.MfaHabilitado,
                u.Roles))
            .ToList();

        return new ResultadoPaginado<UsuarioResumenDto>(datos, pagina, tamanio, total);
    }

    public Task<UsuarioDetalleDto?> ObtenerUsuarioPorIdAsync(Guid id, CancellationToken ct) =>
        db.Usuarios.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UsuarioDetalleDto(
                u.Id,
                u.Identificacion.Valor,
                u.Nombres,
                u.Apellidos,
                u.Correo,
                u.Telefono,
                u.Estado,
                u.MfaHabilitado,
                u.IntentosFallidos,
                u.BloqueadoHasta,
                u.UltimoAcceso,
                u.CreadoEn,
                u.Roles.Select(r => r.Codigo).ToList()))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<RolDto>> ListarRolesAsync(CancellationToken ct) =>
        await db.Roles.AsNoTracking()
            .OrderBy(r => r.Id)
            .Select(r => new RolDto(r.Id, r.Codigo, r.Nombre, r.Descripcion))
            .ToListAsync(ct);

    public Task<bool> ExisteUsuarioAsync(Guid id, CancellationToken ct) =>
        db.Usuarios.AsNoTracking().AnyAsync(u => u.Id == id, ct);

    public async Task<ResultadoPaginado<IntentoAccesoDto>> ListarIntentosAccesoAsync(
        Guid usuarioId,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        var query = db.IntentosAcceso.AsNoTracking()
            .Where(i => i.UsuarioId == usuarioId);

        var total = await query.CountAsync(ct);

        var datos = await query
            .OrderByDescending(i => i.CreadoEn)
            .ThenByDescending(i => i.Id)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .Select(i => new IntentoAccesoDto(
                i.Id,
                i.UsuarioId,
                i.IdentificacionIngresada,
                i.Exitoso,
                i.Motivo,
                i.IpOrigen,
                i.CreadoEn))
            .ToListAsync(ct);

        return new ResultadoPaginado<IntentoAccesoDto>(datos, pagina, tamanio, total);
    }
}
