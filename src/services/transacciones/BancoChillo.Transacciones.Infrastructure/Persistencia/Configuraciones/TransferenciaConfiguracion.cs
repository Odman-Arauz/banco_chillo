using BancoChillo.Transacciones.Domain.Entities;
using BancoChillo.Transacciones.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Transacciones.Infrastructure.Persistencia.Configuraciones;

public sealed class TransferenciaConfiguracion : IEntityTypeConfiguration<Transferencia>
{
    public void Configure(EntityTypeBuilder<Transferencia> builder)
    {
        builder.ToTable("transferencias");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ClaveIdempotencia).IsRequired();
        builder.HasIndex(x => x.ClaveIdempotencia).IsUnique();
        builder.Property(x => x.CuentaOrigen).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CuentaDestino).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Monto).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.Concepto).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Estado)
            .HasConversion(
                estado => estado == EstadoTransferencia.Completada ? "COMPLETADA" : "RECHAZADA",
                estado => estado == "COMPLETADA"
                    ? EstadoTransferencia.Completada
                    : EstadoTransferencia.Rechazada)
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.MotivoRechazo).HasMaxLength(250);
        builder.Property(x => x.SolicitadoPor).IsRequired();
        builder.Property(x => x.FechaCreacion).HasColumnName("creado_en").IsRequired();
    }
}

public sealed class ClaveIdempotenciaConfiguracion : IEntityTypeConfiguration<ClaveIdempotencia>
{
    public void Configure(EntityTypeBuilder<ClaveIdempotencia> builder)
    {
        builder.ToTable("claves_idempotencia");
        builder.HasKey(x => x.Clave);
        builder.Property(x => x.Clave).HasColumnName("clave").ValueGeneratedNever();
        builder.Property(x => x.Endpoint).HasMaxLength(100).IsRequired();
        builder.Property(x => x.HashPeticion).HasColumnType("char(64)").IsRequired();
        builder.Property(x => x.CodigoRespuesta).IsRequired();
        builder.Property(x => x.CuerpoRespuesta).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.CreadoEn).IsRequired();
        builder.Property(x => x.ExpiraEn).IsRequired();
        builder.HasIndex(x => x.ExpiraEn);
    }
}

public sealed class EventoOutboxConfiguracion : IEntityTypeConfiguration<EventoOutbox>
{
    public void Configure(EntityTypeBuilder<EventoOutbox> builder)
    {
        builder.ToTable("outbox");
        builder.HasKey(x => x.EventoId);
        builder.Property(x => x.EventoId).HasColumnName("evento_id").ValueGeneratedNever();
        builder.Property(x => x.Tipo).HasMaxLength(150).IsRequired();
        builder.Property(x => x.OcurridoEn).IsRequired();
        builder.Property(x => x.UsuarioId).IsRequired();
        builder.Property(x => x.ServicioOrigen).HasMaxLength(50).IsRequired();
        builder.Property(x => x.IpOrigen).HasMaxLength(45);
        builder.Property(x => x.CorrelacionId).IsRequired();
        builder.Property(x => x.Datos).HasColumnType("jsonb").IsRequired();
        builder.HasIndex(x => new { x.Tipo, x.OcurridoEn });
    }
}
