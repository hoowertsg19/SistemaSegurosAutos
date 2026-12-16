# Emisión de seguros de auto

API REST en C# con ASP.NET Core, Entity Framework Core y SQL Server. Permite mantener clientes y coberturas, emitir una póliza y consultar las emisiones.

## Ejecución local

Se necesita el SDK de .NET 10 y SQL Server. En Windows la configuración predeterminada usa SQL Server Express LocalDB, instancia `MSSQLLocalDB`, con autenticación integrada. El usuario debe poder crear la base `SegurosAuto`. Use una instancia de desarrollo.

Desde la carpeta que contiene `SegurosAuto.sln`, ejecute en PowerShell los siguientes comandos.

```powershell
dotnet tool restore
dotnet restore
dotnet ef database update --project SegurosAuto.Api
dotnet run --project SegurosAuto.Api --urls http://localhost:5050
```

Abra [Swagger](http://localhost:5050/swagger/index.html). La raíz de la API no tiene página de inicio. Detenga la aplicación con Ctrl+C.

Para otra instancia de SQL Server, establezca la conexión **antes** de aplicar la migración y ejecutar la API. Ejemplo para una instancia predeterminada local de Windows.

```powershell
$env:ConnectionStrings__Seguros = "Server=localhost;Database=SegurosAuto;Integrated Security=true;TrustServerCertificate=true"
```

No guarde contraseñas en el repositorio. La configuración de desarrollo admite certificados locales y la API no implementa autenticación. Utilice datos ficticios.

## Probar una emisión

La migración inicial crea una cliente ficticia con ID 1 y tres coberturas. Robo cuesta 150, Choque cuesta 200 y Responsabilidad civil cuesta 100 en las unidades monetarias del ejemplo.

En Swagger, abra `POST /api/polizas/emitir`, seleccione **Try it out**, reemplace el cuerpo por el siguiente JSON y pulse **Execute**.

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

Se espera **201 Created**, prima total de **350** y suma asegurada de **15000**. La cabecera `Location` apunta al detalle. Use el `id` numérico de la respuesta para consultar la póliza. El `numeroPoliza` es un identificador único independiente.

También puede importar la [colección de Postman](Postman/SegurosAuto.postman_collection.json) y ejecutarla en orden. La variable `base` contiene la URL local. La colección presupone el catálogo inicial, guarda el ID emitido y deja una póliza en el historial por ejecución.

## Operaciones

| Método | Ruta | Resultado |
|---|---|---|
| GET | `/api/clientes`, `/api/coberturas` | Lista del catálogo |
| POST | `/api/clientes`, `/api/coberturas` | Registro creado (201) |
| GET | `/api/clientes/{id}`, `/api/coberturas/{id}` | Registro por ID |
| PUT | `/api/clientes/{id}`, `/api/coberturas/{id}` | Sustitución de los datos editables (204) |
| DELETE | `/api/clientes/{id}`, `/api/coberturas/{id}` | Eliminación si no existen referencias (204) |
| POST | `/api/polizas/emitir` | Emisión (201) |
| GET | `/api/polizas/{id}` | Detalle con cliente, vehículo y coberturas |
| GET | `/api/polizas` | Historial de más reciente a más antiguo |

La API devuelve 400 para datos inválidos o coberturas repetidas, 404 para registros inexistentes y 409 para conflictos como una identificación duplicada o la eliminación de una cobertura utilizada.

## Decisiones y supuestos del prototipo

- El enunciado menciona CRUD sin indicar entidades. Se aplica a clientes y coberturas. Los vehículos se registran al emitir y las pólizas solo admiten emisión y consulta.
- Para el prototipo se admiten vehículos desde 1886 hasta el año siguiente al actual (UTC), ambos incluidos. El límite superior permite registrar modelos del próximo año. Fuera de ese rango, la API responde con 400 y no registra la emisión.
- Se toma el valor comercial como suma asegurada. La prima sigue la fórmula de ejemplo del enunciado. El servidor suma los montos de las coberturas seleccionadas y descarta cualquier prima enviada por el consumidor.
- Cada emisión registra el vehículo tal como se declaró, incluso si la placa ya apareció antes. La póliza conserva el nombre y el monto de cada cobertura aplicada. Los datos del cliente se consultan desde el registro actual.
- Los importes se manejan con `decimal`. Se admiten importes positivos con hasta dos decimales. La fecha de emisión se registra en UTC y el número de póliza se genera como GUID con índice único.
- Los controladores gestionan HTTP, los servicios aplican las reglas y `ContextoSeguros` gestiona el acceso a datos mediante EF Core. Una sola llamada a `SaveChangesAsync` guarda la emisión completa en una transacción.

### Por qué se conserva el monto aplicado

`Coberturas.MontoCobertura` indica el precio vigente del catálogo. `PolizaCoberturas.MontoAplicado` registra cuánto aportó esa cobertura a la prima de una póliza concreta. Si Robo pasa de 150 a 300, el detalle de una póliza emitida antes del cambio debe seguir mostrando 150 para que el desglose coincida con la prima original.

Esta decisión es compatible con la tercera forma normal (3FN). El monto aplicado depende de la clave completa `(PolizaId, CoberturaId)`. Conocer solo la cobertura no basta para saber cuánto se aplicó en cada emisión. Conservar ese importe requiere espacio adicional, pero permite reconstruir el desglose histórico sin consultar tarifas anteriores.

## Modelo de datos

```mermaid
erDiagram
    Clientes ||--o{ Polizas : contrata
    Vehiculos ||--o{ Polizas : figura_en
    Polizas ||--|{ PolizaCoberturas : incluye
    Coberturas ||--o{ PolizaCoberturas : origina
    PolizaCoberturas {
        int PolizaId PK,FK
        int CoberturaId PK,FK
        string NombreAplicado
        decimal MontoAplicado
    }
```

## Pruebas automatizadas

Ejecute `dotnet test` desde la raíz. Las pruebas verifican el cálculo decimal, la emisión, la consulta, el historial, los catálogos, las validaciones y la numeración concurrente.

Las pruebas de integración crean y eliminan una base exclusiva con nombre aleatorio en LocalDB. Para usar otro servidor, configure `SQL_PRUEBAS` con una conexión de desarrollo que permita crear y eliminar bases. El nombre de la base se genera en cada ejecución. Para ejecutar solo la prueba del cálculo sin SQL Server, use `dotnet test --filter FullyQualifiedName~PruebasPrima`.
