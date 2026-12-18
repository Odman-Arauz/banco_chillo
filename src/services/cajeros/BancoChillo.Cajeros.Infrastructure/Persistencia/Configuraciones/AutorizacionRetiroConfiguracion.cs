using BancoChillo.Cajeros.Domain.Operaciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class AutorizacionRetiroConfiguracion : IEntityTypeConfiguration<AutorizacionRetiro>
{
    public void Configure(EntityTypeBuilder<AutorizacionRetiro> builder)
    {
        builder.ToTable("autorizaciones_retiro");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.SesionCajaId).IsRequired();
        builder.Property(a => a.NumeroCuenta).HasMaxLength(20).IsRequired();
        builder.Property(a => a.Monto).HasPrecision(14, 2).IsRequired();
        builder.Property(a => a.SupervisorId).IsRequired();
        builder.Property(a => a.CreadoEn).IsRequired();
        builder.Property(a => a.ExpiraEn).IsRequired();
    }
}
