using Microsoft.EntityFrameworkCore;
using SegurosAuto.Api.Datos;

var constructor = WebApplication.CreateBuilder(args);
constructor.Services.AddDbContext<ContextoSeguros>(opciones =>
    opciones.UseSqlServer(constructor.Configuration.GetConnectionString("Seguros")));
constructor.Services.AddControllers().ConfigureApiBehaviorOptions(opciones =>
{
    opciones.InvalidModelStateResponseFactory = contexto =>
    {
        var errores = contexto.ModelState.Where(c => c.Value?.Errors.Count > 0)
            .ToDictionary(c => c.Key, c => c.Value!.Errors.Select(e =>
                e.ErrorMessage.StartsWith("Campo:") ? e.ErrorMessage[6..].Trim() : "Dato ausente o formato incorrecto.").ToArray());
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new Microsoft.AspNetCore.Mvc.ValidationProblemDetails(errores)
        { Title = "Revise los datos enviados.", Status = 400 });
    };
});
constructor.Services.AddEndpointsApiExplorer();
constructor.Services.AddSwaggerGen(opciones =>
{
    opciones.SwaggerDoc("v1", new()
    {
        Title = "Emisión de seguros de auto",
        Version = "v1",
        Description = "Todos los importes se expresan en dólares estadounidenses (USD). Envíe los valores como números, sin símbolo de moneda."
    });
    opciones.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "SegurosAuto.Api.xml"));
});

constructor.Services.AddScoped<SegurosAuto.Api.Servicios.ServicioCliente>();
constructor.Services.AddScoped<SegurosAuto.Api.Servicios.ServicioCobertura>();
constructor.Services.AddScoped<SegurosAuto.Api.Servicios.ServicioPoliza>();
constructor.Services.AddExceptionHandler<SegurosAuto.Api.Controladores.ManejoErrores>();
constructor.Services.AddProblemDetails();

var aplicacion = constructor.Build();
aplicacion.UseExceptionHandler();
aplicacion.UseSwagger();
aplicacion.UseSwaggerUI(opciones =>
{
    opciones.SwaggerEndpoint("/swagger/v1/swagger.json", "Seguros de auto");
    opciones.DocumentTitle = "Seguros de auto";
});
aplicacion.MapControllers();
aplicacion.Run();

public partial class Program { }
