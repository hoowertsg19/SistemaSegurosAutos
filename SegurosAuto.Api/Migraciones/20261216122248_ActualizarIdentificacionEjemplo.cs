using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SegurosAuto.Api.Migraciones
{
    /// <inheritdoc />
    public partial class ActualizarIdentificacionEjemplo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Conservar la identificación si el usuario ya modificó el cliente de ejemplo.
            migrationBuilder.Sql("""
                UPDATE Clientes SET Identificacion = N'0010101909999F'
                WHERE Id = 1 AND Identificacion = N'DEMO-001'
                  AND NOT EXISTS (SELECT 1 FROM Clientes WHERE REPLACE(Identificacion, '-', '') = N'0010101909999F');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Clientes SET Identificacion = N'DEMO-001'
                WHERE Id = 1 AND Identificacion = N'0010101909999F'
                  AND NOT EXISTS (SELECT 1 FROM Clientes WHERE Identificacion = N'DEMO-001');
                """);
        }
    }
}
