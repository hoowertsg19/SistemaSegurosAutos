namespace SegurosAuto.Api.Servicios;

public class ErrorSolicitud(int estado, string mensaje) : Exception(mensaje)
{
    public int Estado { get; } = estado;
}
