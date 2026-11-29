using BancoChillo.Auditoria.Domain.Registros;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Auditoria.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Mapeo de RegistroAuditoria a auditoria_bc.bitacora_operaciones
/// (database/schema/06-auditoria/01-auditoria-schema.sql).
/// </summary>
public sealed class RegistroAuditoriaConfiguracion : IEntityTypeConfiguration<RegistroAuditoria>
{
    public void Configure(EntityTypeBuilder<RegistroAuditoria> builder)
    {
        builder.ToTable("bitacora_operaciones");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).UseIdentityByDefaultColumn();

        builder.Property(r => r.EventoId).IsRequired();
        builder.HasIndex(r => r.EventoId).IsUnique();

        builder.Property(r => r.TipoOperacion).HasMaxLength(30).IsRequired();
        builder.Property(r => r.UsuarioId).IsRequired();
        builder.Property(r => r.ServicioOrigen).HasMaxLength(40).IsRequired();

        builder.Property(r => r.DatosAntes).HasColumnType("jsonb");
        builder.Property(r => r.DatosDespues).HasColumnType("jsonb");
        builder.Property(r => r.IpOrigen).HasMaxLength(45);
        builder.Property(r => r.FechaTimestamp).HasColumnType("timestamp with time zone").IsRequired();

        builder.Property(r => r.HashAnterior).HasColumnType("char(64)").HasMaxLength(64);
        builder.Property(r => r.HashIntegridad).HasColumnType("char(64)").HasMaxLength(64).IsRequired();

        builder.HasIndex(r => r.FechaTimestamp).HasDatabaseName("idx_bitacora_operaciones_fecha");
        builder.HasIndex(r => r.UsuarioId).HasDatabaseName("idx_bitacora_operaciones_usuario");
        builder.HasIndex(r => r.TipoOperacion).HasDatabaseName("idx_bitacora_operaciones_tipo");
    }
}
