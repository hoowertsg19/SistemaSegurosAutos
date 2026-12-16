using Microsoft.EntityFrameworkCore;
using SegurosAuto.Api.Datos;
using SegurosAuto.Api.DTOs;
using SegurosAuto.Api.Modelos;

namespace SegurosAuto.Api.Servicios;

public class ServicioCobertura(ContextoSeguros datos)
{
    public Task<List<Cobertura>> ListarAsync() =>
        datos.Coberturas.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    public async Task<Cobertura> ObtenerAsync(int id) =>
        await datos.Coberturas.FindAsync(id) ?? throw new ErrorSolicitud(404, "Cobertura inexistente.");

    public async Task<Cobertura> CrearAsync(DatosCobertura entrada)
    {
        var cobertura = new Cobertura
        {
            Nombre = entrada.Nombre.Trim(),
            MontoCobertura = entrada.MontoCobertura
        };
        datos.Coberturas.Add(cobertura);
        await datos.SaveChangesAsync();
        return cobertura;
    }

    public async Task ActualizarAsync(int id, DatosCobertura entrada)
    {
        var cobertura = await ObtenerAsync(id);
        cobertura.Nombre = entrada.Nombre.Trim();
        cobertura.MontoCobertura = entrada.MontoCobertura;
        await datos.SaveChangesAsync();
    }

    public async Task EliminarAsync(int id)
    {
        datos.Coberturas.Remove(await ObtenerAsync(id));
        await datos.SaveChangesAsync();
    }
}
