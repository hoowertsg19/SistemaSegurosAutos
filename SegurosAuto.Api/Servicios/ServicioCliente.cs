using Microsoft.EntityFrameworkCore;
using SegurosAuto.Api.Datos;
using SegurosAuto.Api.DTOs;
using SegurosAuto.Api.Modelos;

namespace SegurosAuto.Api.Servicios;

public class ServicioCliente(ContextoSeguros datos)
{
    public Task<List<Cliente>> ListarAsync() =>
        datos.Clientes.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    public async Task<Cliente> ObtenerAsync(int id) =>
        await datos.Clientes.FindAsync(id) ?? throw new ErrorSolicitud(404, "Cliente inexistente.");

    public async Task<Cliente> CrearAsync(DatosCliente entrada)
    {
        var cliente = new Cliente
        {
            Nombre = entrada.Nombre.Trim(),
            Identificacion = IdentificacionNicaraguenseAttribute.Normalizar(entrada.Identificacion),
            Correo = entrada.Correo.Trim()
        };
        datos.Clientes.Add(cliente);
        await datos.SaveChangesAsync();
        return cliente;
    }

    public async Task ActualizarAsync(int id, DatosCliente entrada)
    {
        var cliente = await ObtenerAsync(id);
        cliente.Nombre = entrada.Nombre.Trim();
        cliente.Identificacion = IdentificacionNicaraguenseAttribute.Normalizar(entrada.Identificacion);
        cliente.Correo = entrada.Correo.Trim();
        await datos.SaveChangesAsync();
    }

    public async Task EliminarAsync(int id)
    {
        datos.Clientes.Remove(await ObtenerAsync(id));
        await datos.SaveChangesAsync();
    }
}
