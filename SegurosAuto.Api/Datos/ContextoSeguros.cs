using Microsoft.EntityFrameworkCore;
using SegurosAuto.Api.Modelos;

namespace SegurosAuto.Api.Datos;

public class ContextoSeguros(DbContextOptions<ContextoSeguros> opciones) : DbContext(opciones)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<Cobertura> Coberturas => Set<Cobertura>();
    public DbSet<Poliza> Polizas => Set<Poliza>();
    public DbSet<PolizaCobertura> PolizaCoberturas => Set<PolizaCobertura>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        var cliente = modelo.Entity<Cliente>();
        cliente.Property(c => c.Nombre).HasMaxLength(120);
        cliente.Property(c => c.Identificacion).HasMaxLength(30);
        cliente.Property(c => c.Correo).HasMaxLength(254);
        cliente.HasIndex(c => c.Identificacion).IsUnique();
        cliente.HasData(new Cliente { Id = 1, Nombre = "Ana López", Identificacion = "0010101909999F", Correo = "ana@example.com" });

        var cobertura = modelo.Entity<Cobertura>();
        cobertura.Property(c => c.Nombre).HasMaxLength(100);
        cobertura.Property(c => c.MontoCobertura).HasPrecision(14, 2);
        cobertura.HasData(
            new Cobertura { Id = 1, Nombre = "Robo", MontoCobertura = 150m },
            new Cobertura { Id = 2, Nombre = "Choque", MontoCobertura = 200m },
            new Cobertura { Id = 3, Nombre = "Responsabilidad civil", MontoCobertura = 100m });

        var vehiculo = modelo.Entity<Vehiculo>();
        vehiculo.Property(v => v.Placa).HasMaxLength(20);
        vehiculo.Property(v => v.Marca).HasMaxLength(60);
        vehiculo.Property(v => v.Modelo).HasMaxLength(60);
        vehiculo.Property(v => v.ValorComercial).HasPrecision(14, 2);

        var poliza = modelo.Entity<Poliza>();
        poliza.HasIndex(p => p.NumeroPoliza).IsUnique();
        poliza.Property(p => p.PrimaTotal).HasPrecision(24, 2);
        poliza.Property(p => p.SumaAsegurada).HasPrecision(14, 2);
        poliza.HasOne(p => p.Cliente).WithMany().HasForeignKey(p => p.ClienteId).OnDelete(DeleteBehavior.Restrict);
        poliza.HasOne(p => p.Vehiculo).WithMany().HasForeignKey(p => p.VehiculoId).OnDelete(DeleteBehavior.Restrict);

        var detalle = modelo.Entity<PolizaCobertura>();
        detalle.HasKey(d => new { d.PolizaId, d.CoberturaId });
        detalle.Property(d => d.NombreAplicado).HasMaxLength(100);
        detalle.Property(d => d.MontoAplicado).HasPrecision(14, 2);
        detalle.HasOne<Cobertura>().WithMany().HasForeignKey(d => d.CoberturaId).OnDelete(DeleteBehavior.Restrict);
    }
}
