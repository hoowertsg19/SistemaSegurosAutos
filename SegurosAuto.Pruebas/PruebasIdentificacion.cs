using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SegurosAuto.Api.Modelos;

namespace SegurosAuto.Pruebas;

public class PruebasIdentificacion(ServidorPruebas servidor) : IClassFixture<ServidorPruebas>
{
    private const string Ruta = "/api/clientes";
    private static object Datos(string identificacion) =>
        new { nombre = "Cliente de prueba", identificacion, correo = "cliente@example.org" };

    [Theory]
    [InlineData("001-290296-0001x", "0012902960001X")]
    [InlineData("0012902009999M", "0012902009999M")]
    [InlineData("  j0001234567891  ", "J0001234567891")]
    [InlineData("N0001234567892", "N0001234567892")]
    [InlineData("R0001234567893", "R0001234567893")]
    [InlineData("E0001234567894", "E0001234567894")]
    public async Task Crear_AceptaFormatosNacionalesYGuardaSinGuiones(string entrada, string esperada)
    {
        using var api = servidor.CreateClient();
        var respuesta = await api.PostAsJsonAsync(Ruta, Datos(entrada));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cliente = await api.GetFromJsonAsync<Cliente>(respuesta.Headers.Location);
        Assert.Equal(esperada, cliente!.Identificacion);
    }

    [Theory]
    [InlineData("DEMO-001")]
    [InlineData("0000300766011M")]
    [InlineData("001-310499-0001A")]
    [InlineData("0012902990001A")]
    [InlineData("001-0101900001A")]
    [InlineData("001010190-0001A")]
    [InlineData("001-010190-0001-A")]
    [InlineData("00101019000010")]
    [InlineData("0010101900001Ñ")]
    [InlineData("P0001234567890")]
    [InlineData("J000123456789")]
    [InlineData("R00012345678901")]
    [InlineData("E000123456789A")]
    [InlineData("N000-123456-7890")]
    [InlineData("  ")]
    public async Task Crear_RechazaIdentificacionInvalida(string entrada)
    {
        using var api = servidor.CreateClient();
        var respuesta = await api.PostAsJsonAsync(Ruta, Datos(entrada));
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(error.GetProperty("errors").TryGetProperty("Identificacion", out _));
    }

    [Fact]
    public async Task Actualizar_ValidaElFormatoYEvitaDuplicadosEntrePresentaciones()
    {
        using var api = servidor.CreateClient();
        var creado = await api.PostAsJsonAsync(Ruta, Datos("J0001234567895"));
        var enlace = creado.Headers.Location;
        var cambio = await api.PutAsJsonAsync(enlace, Datos("001-150595-9999k"));
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        var repetido = await api.PostAsJsonAsync(Ruta, Datos("0011505959999K"));
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        var invalido = await api.PutAsJsonAsync(enlace, Datos("ABC"));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        var actual = await api.GetFromJsonAsync<Cliente>(enlace);
        Assert.Equal("0011505959999K", actual!.Identificacion);
    }

    [Fact]
    public async Task Actualizar_RechazaCedulaDelClienteDeEjemploAunqueIncluyaGuiones()
    {
        using var api = servidor.CreateClient();
        var creado = await api.PostAsJsonAsync(Ruta, Datos("J0001234567896"));
        var respuesta = await api.PutAsJsonAsync(creado.Headers.Location, Datos("001-010190-9999f"));
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }
}
