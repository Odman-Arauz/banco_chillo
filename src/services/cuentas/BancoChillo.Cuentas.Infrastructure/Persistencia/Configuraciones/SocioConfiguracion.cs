using BancoChillo.Cuentas.Domain.Socios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Configuraciones;

public sealed class SocioConfiguracion : IEntityTypeConfiguration<Socio>
{
    public void Configure(EntityTypeBuilder<Socio> builder)
    {
        builder.ToTable("socios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityByDefaultColumn();
        builder.Property(x => x.Cedula)
            .HasColumnName("cedula")
            .HasMaxLength(10)
            .IsRequired()
            .HasConversion(x => x.Valor, x => Cedula.Crear(x));
        builder.HasIndex(x => x.Cedula).IsUnique();
        builder.Property(x => x.Nombres).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Apellidos).HasMaxLength(120).IsRequired();
        builder.Property(x => x.FechaNacimiento).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(120);
        builder.Property(x => x.Telefono).HasMaxLength(20);
        builder.Property(x => x.Direccion).HasMaxLength(250);
        builder.Property(x => x.Estado).HasMaxLength(20).IsRequired();
    }
}
