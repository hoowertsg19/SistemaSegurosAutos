using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Api.Controladores;

public class ManejoErrores : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken token)
    {
        var (estado, mensaje) = error switch
        {
            ErrorSolicitud solicitud => (solicitud.Estado, solicitud.Message),
            DbUpdateConcurrencyException => (409, "Otro proceso modificó el registro. Vuelva a consultarlo."),
            DbUpdateException { InnerException: SqlException { Number: 547 } } =>
                (409, "La operación entra en conflicto con registros relacionados."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                (409, "Ya existe un registro con ese identificador único."),
            _ => (500, "No se pudo completar la operación.")
        };

        await Results.Problem(title: mensaje, statusCode: estado).ExecuteAsync(contexto);
        return true;
    }
}
