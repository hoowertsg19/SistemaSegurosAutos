using Microsoft.EntityFrameworkCore;
using SegurosAuto.Api.Datos;
using SegurosAuto.Api.DTOs;
using SegurosAuto.Api.Modelos;

namespace SegurosAuto.Api.Servicios;

public class ServicioPoliza(ContextoSeguros datos)
{
    public static decimal CalcularPrima(IEnumerable<Cobertura> coberturas) =>
        coberturas.Sum(c => c.MontoCobertura);

    public async Task<Poliza> EmitirAsync(SolicitudEmision solicitud)
    {
        var ids = solicitud.CoberturaIds;
        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
            throw new ErrorSolicitud(400, "Las coberturas deben tener identificadores positivos y sin repetir.");

        var cliente = await datos.Clientes.FindAsync(solicitud.ClienteId)
            ?? throw new ErrorSolicitud(404, "El cliente no existe.");
        var coberturas = await datos.Coberturas.Where(c => ids.Contains(c.Id)).ToListAsync();
        if (coberturas.Count != ids.Length)
            throw new ErrorSolicitud(404, "Una o más coberturas no existen.");

        var auto = solicitud.Vehiculo;
        var poliza = new Poliza
        {
            Cliente = cliente,
            Vehiculo = new Vehiculo
            {
                Placa = auto.Placa.Trim().ToUpperInvariant(),
                Marca = auto.Marca.Trim(),
                Modelo = auto.Modelo.Trim(),
                Anio = auto.Anio,
                ValorComercial = auto.ValorComercial
            },
            SumaAsegurada = auto.ValorComercial,
            PrimaTotal = CalcularPrima(coberturas),
            Coberturas = coberturas.Select(c => new PolizaCobertura
            {
                CoberturaId = c.Id,
                NombreAplicado = c.Nombre,
                MontoAplicado = c.MontoCobertura
            }).ToList()
        };

        // EF guarda el vehículo, la póliza y sus coberturas en una sola transacción.
        datos.Polizas.Add(poliza);
        await datos.SaveChangesAsync();
        return poliza;
    }

    public Task<Poliza?> ConsultarAsync(int id) =>
        datos.Polizas.AsNoTracking().Include(p => p.Cliente).Include(p => p.Vehiculo)
            .Include(p => p.Coberturas).SingleOrDefaultAsync(p => p.Id == id);

    public Task<List<ResumenPoliza>> HistorialAsync() =>
        datos.Polizas.OrderByDescending(p => p.FechaEmision).ThenByDescending(p => p.Id)
            .Select(p => new ResumenPoliza(p.Id, p.NumeroPoliza, p.FechaEmision, p.Cliente.Nombre,
                p.Vehiculo.Placa, p.SumaAsegurada, p.PrimaTotal)).ToListAsync();
}

/// <param name="Id">Identificador para consultar el detalle de la póliza.</param>
/// <param name="NumeroPoliza">Número único asignado al emitir la póliza.</param>
/// <param name="FechaEmision">Fecha y hora de emisión en UTC.</param>
/// <param name="Cliente">Nombre del cliente asegurado.</param>
/// <param name="Placa">Placa del vehículo asegurado.</param>
/// <param name="SumaAsegurada">Valor asegurado del vehículo en USD.</param>
/// <param name="PrimaTotal">Importe total a pagar por la póliza en USD.</param>
public record ResumenPoliza(int Id, Guid NumeroPoliza, DateTimeOffset FechaEmision,
    string Cliente, string Placa, decimal SumaAsegurada, decimal PrimaTotal);
