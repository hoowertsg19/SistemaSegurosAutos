<h1 align="center">
  <img src="docs/portada.svg" width="100%" alt="Emisión de seguros de auto · Prueba técnica de API REST">
</h1>

<p align="center">
  <a href="SegurosAuto.Api/Program.cs"><img src="docs/insignias/csharp.svg" alt="C# 14" height="22"></a>
  <a href="SegurosAuto.Api/SegurosAuto.Api.csproj"><img src="docs/insignias/aspnet.svg" alt="ASP.NET Core 10" height="22"></a>
  <a href="SegurosAuto.Api/Datos/ContextoSeguros.cs"><img src="docs/insignias/efcore.svg" alt="Entity Framework Core 10" height="22"></a>
  <a href="SegurosAuto.Api/Migraciones"><img src="docs/insignias/sqlserver.svg" alt="SQL Server 2022" height="22"></a>
  <a href="SegurosAuto.Pruebas/SegurosAuto.Pruebas.csproj"><img src="docs/insignias/xunit.svg" alt="xUnit 2.9.3" height="22"></a>
</p>

API REST para emitir y consultar pólizas de automóvil. El servidor calcula la prima según las coberturas elegidas y asigna un número único a cada póliza. Todos los importes se expresan en **dólares estadounidenses (USD)**.

<p align="center">
  <a href="#instalación"><strong>Instalación</strong></a> &nbsp; · &nbsp;
  <a href="#primera-emisión"><strong>Primera emisión</strong></a> &nbsp; · &nbsp;
  <a href="#diseño"><strong>Diseño</strong></a> &nbsp; · &nbsp;
  <a href="#pruebas"><strong>Pruebas</strong></a>
</p>

## Instalación

Necesita **Git**, el **SDK de .NET 10** y **SQL Server 2019 o superior** (probado en SQL Server 2022). La cuenta de SQL Server debe tener permisos para crear bases de datos. Los comandos se ejecutan en PowerShell.

**1. Clone el repositorio y restaure las dependencias.**

```powershell
git clone https://github.com/hoowertsg19/SistemaSegurosAutos.git
cd SistemaSegurosAutos
dotnet tool restore
dotnet restore
```

**2. Configure la conexión.** Si utiliza SQL Server Express LocalDB en Windows (`MSSQLLocalDB`), continúe con el paso 3.

<details>
<summary>Usar otra instancia de SQL Server</summary>

Sustituya `localhost` por el nombre de su servidor en SSMS. Este ejemplo usa autenticación de Windows. Ejecute los siguientes pasos en la misma terminal para conservar la configuración.

```powershell
$env:ConnectionStrings__Seguros = "Server=localhost;Database=SegurosAuto;Integrated Security=true;TrustServerCertificate=true"
```

</details>

**3. Cree la base e inicie la API.** Las [migraciones de EF Core](SegurosAuto.Api/Migraciones) crean o actualizan `SegurosAuto` e incluyen un cliente y tres coberturas de ejemplo.

```powershell
dotnet ef database update --project SegurosAuto.Api
dotnet run --project SegurosAuto.Api --urls http://localhost:5050
```

Abra [Swagger](http://localhost:5050/swagger/index.html) o importe la [colección de Postman](Postman/SegurosAuto.postman_collection.json). El prototipo es local y no requiere autenticación. Use datos ficticios.

## Primera emisión

En Swagger, abra `POST /api/polizas/emitir`, seleccione **Try it out**, pegue el cuerpo y pulse **Execute**.

```json
{
  "clienteId": 1,
  "vehiculo": {
    "placa": "M123456",
    "marca": "Toyota",
    "modelo": "Yaris",
    "anio": 2020,
    "valorComercial": 15000
  },
  "coberturaIds": [1, 2]
}
```

Con el catálogo inicial, la API responde `201 Created`. La prima es **350 USD** por Robo (150 USD) y Choque (200 USD). La suma asegurada es **15 000 USD**.

| Operación | Ruta |
| --- | --- |
| Gestionar clientes y coberturas | `/api/clientes` y `/api/coberturas` (CRUD) |
| Consultar el detalle con el `id` recibido | `GET /api/polizas/{id}` |
| Revisar el historial | `GET /api/polizas` |

## Diseño

El [controlador](SegurosAuto.Api/Controladores/PolizasController.cs) gestiona HTTP, el [servicio](SegurosAuto.Api/Servicios/ServicioPoliza.cs) aplica las reglas de emisión y el [contexto de EF Core](SegurosAuto.Api/Datos/ContextoSeguros.cs) guarda los datos en SQL Server.

| Decisión | Motivo |
| --- | --- |
| Code First y migraciones | Cada versión del código incluye los cambios necesarios en la base. |
| [DTO de emisión](SegurosAuto.Api/DTOs/Solicitudes.cs) | El servidor conserva el control del cálculo de la prima y de la numeración de la póliza. |
| Importes en `decimal` | Los cálculos conservan los centavos. |
| Una transacción por emisión | Si falla el registro de una cobertura, se revierten todos los cambios de la emisión. |

```mermaid
erDiagram
    Clientes ||--o{ Polizas : contrata
    Vehiculos ||--o{ Polizas : figura_en
    Polizas ||--|{ PolizaCoberturas : incluye
    Coberturas ||--o{ PolizaCoberturas : origina
    PolizaCoberturas {
        int PolizaId PK, FK
        int CoberturaId PK, FK
        string NombreAplicado
        decimal MontoAplicado
    }
```

**¿Por qué se creó `PolizaCoberturas`?** Una póliza puede incluir varias coberturas y una misma cobertura puede formar parte de muchas pólizas. Esta tabla intermedia representa esa relación de muchos a muchos. La clave compuesta `(PolizaId, CoberturaId)` impide agregar dos veces la misma cobertura a una póliza.

En el ejemplo se guardan dos filas, una para Robo (150 USD) y otra para Choque (200 USD). Cada fila conserva el nombre y el monto aplicados al emitir la póliza. Si después Robo sube a 180 USD, el detalle de esa póliza sigue mostrando 150 USD por Robo y una prima total de **350 USD**.

<details>
<summary>Reglas de negocio y supuestos del prototipo</summary>

- **Emisión.** Se exige al menos una cobertura. El servidor suma los importes seleccionados para calcular la prima y toma el valor comercial del vehículo como suma asegurada.
- **Vehículo.** Cada emisión conserva los datos declarados. Se admiten modelos desde 1886 hasta el año siguiente al actual (UTC).
- **Identificación.** Se valida el formato de la [cédula](https://dgienlinea.dgi.gob.ni/seguridad/registro_usuario.php?opcion=2) o del [RUC de Nicaragua](https://www.dgi.gob.ni/pdfNoticia/1715). Se guarda en mayúsculas y sin guiones para evitar duplicados. No se comprueba la letra de control ni la inscripción oficial.

</details>

## Pruebas

Desde la raíz del proyecto, en otra terminal, ejecute las [pruebas de xUnit](SegurosAuto.Pruebas). Las de integración crean y eliminan una base temporal en LocalDB.

<details>
<summary>Ejecutar las pruebas con otro servidor SQL</summary>

Sustituya `localhost` por una instancia de desarrollo con permisos para crear y eliminar bases. Las pruebas generan un nombre de base distinto en cada ejecución.

```powershell
$env:SQL_PRUEBAS = "Server=localhost;Integrated Security=true;TrustServerCertificate=true"
```

</details>

```powershell
dotnet test
```

Para comprobar solo el cálculo de la prima sin SQL Server, ejecute `dotnet test --filter FullyQualifiedName~PruebasPrima`.

---

<p align="center">
  <sub>Prueba técnica para</sub><br><br>
  <a href="https://www.lafise.com/sln/">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="https://cdn.lafise.com/public/brand/seguros-lafise/png/logo-seguros-lafise-blanco.png">
      <img alt="Seguros LAFISE" width="180" src="https://cdn.lafise.com/public/brand/seguros-lafise/png/logo-seguros-lafise-verde.png">
    </picture>
  </a>
</p>
