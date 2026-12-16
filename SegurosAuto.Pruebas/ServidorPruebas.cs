using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SegurosAuto.Api.Datos;

namespace SegurosAuto.Pruebas;

public sealed class ServidorPruebas : IDisposable
{
    private readonly WebApplicationFactory<Program> servidorBase = new();
    private readonly WebApplicationFactory<Program> servidor;
    public HttpClient CreateClient() => servidor.CreateClient();
    private readonly string nombre = $"SegurosPruebas_{Guid.NewGuid():N}";

    private void Configurar(IWebHostBuilder servidor)
    {
        var cadena = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("SQL_PRUEBAS")
            ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true");
        cadena.InitialCatalog = nombre;
        servidor.UseSetting("ConnectionStrings:Seguros", cadena.ConnectionString);
    }

    public ServidorPruebas()
    {
        servidor = servidorBase.WithWebHostBuilder(Configurar);
        using var alcance = servidor.Services.CreateScope();
        var baseDatos = alcance.ServiceProvider.GetRequiredService<ContextoSeguros>().Database;
        if (baseDatos.GetDbConnection().Database != nombre)
            throw new InvalidOperationException("No se configuró la base de pruebas.");
        baseDatos.Migrate();
    }

    public void Dispose()
    {
        try
        {
            using var alcance = servidor.Services.CreateScope();
            var baseDatos = alcance.ServiceProvider.GetRequiredService<ContextoSeguros>().Database;
            if (baseDatos.GetDbConnection().Database == nombre)
                baseDatos.EnsureDeleted();
        }
        finally
        {
            servidorBase.Dispose();
        }
    }
}
