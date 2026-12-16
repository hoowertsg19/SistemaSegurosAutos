<h1 align="center">
  <img src="docs/portada.svg" width="100%" alt="Emisión de seguros de auto · Prueba técnica de API REST">
</h1>

<p align="center">
  <a href="#ejecución-local"><strong>Instalación</strong></a> &nbsp; · &nbsp;
  <a href="#primera-emisión"><strong>Primera emisión</strong></a> &nbsp; · &nbsp;
  <a href="#endpoints"><strong>Endpoints</strong></a> &nbsp; · &nbsp;
  <a href="#modelo-de-datos"><strong>Modelo de datos</strong></a> &nbsp; · &nbsp;
  <a href="#pruebas"><strong>Pruebas</strong></a>
</p>

Un ejecutivo selecciona un cliente, registra el vehículo y elige las coberturas. La API calcula la prima, genera un número de póliza único y guarda la emisión para consultar su detalle o el historial.

**C# · ASP.NET Core 10 · Entity Framework Core 10 · SQL Server**

## Ejecución local

Se necesita el SDK de .NET 10 y una instancia de SQL Server de desarrollo con permisos para crear bases de datos. La [configuración predeterminada](SegurosAuto.Api/appsettings.json) utiliza SQL Server Express LocalDB en Windows, con autenticación integrada e instancia `MSSQLLocalDB`.

```powershell
git clone https://github.com/hoowertsg19/SistemaSegurosAutos.git
cd SistemaSegurosAutos
dotnet tool restore
dotnet restore
```

<details>
<summary><strong>Usar otra instancia de SQL Server</strong></summary>

Antes de crear la base, defina la conexión en la misma sesión de PowerShell. Este ejemplo utiliza la instancia predeterminada de Windows y autenticación integrada.

```powershell
$env:ConnectionStrings__Seguros = "Server=localhost;Database=SegurosAuto;Integrated Security=true;TrustServerCertificate=true"
```

Adapte el servidor y la autenticación a su entorno. Mantenga las credenciales fuera del repositorio.

</details>

Desde la raíz de la solución, aplique las [migraciones](SegurosAuto.Api/Migraciones) para crear o actualizar `SegurosAuto` con datos de ejemplo y luego inicie la API.

```powershell
dotnet ef database update --project SegurosAuto.Api
dotnet run --project SegurosAuto.Api --urls http://localhost:5050
```

Abra **[Swagger en localhost](http://localhost:5050/swagger/index.html)**. La raíz `/` no tiene página de inicio. Para detener el servidor, pulse `Ctrl+C`.

> [!NOTE]
> Este prototipo se ejecuta en un entorno local sin autenticación. Utilice únicamente datos ficticios.

## Primera emisión

La migración registra a Ana López con ID `1` y crea las coberturas de Robo (`1`), Choque (`2`) y Responsabilidad civil (`3`). En Swagger, abra **`POST /api/polizas/emitir`**, seleccione **Try it out**, pegue el siguiente cuerpo y pulse **Execute**.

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

Con el catálogo inicial, la respuesta es **`201 Created`**. La cabecera `Location` apunta al detalle de la nueva póliza.

| Coberturas seleccionadas | Prima total | Suma asegurada |
| :--- | ---: | ---: |
| Robo (150) + Choque (200) | **350** | **15 000** |

Copie el `id` numérico de la respuesta en `GET /api/polizas/{id}` para verificar el desglose. El campo `numeroPoliza` identifica la póliza mediante un GUID y es independiente del ID interno.

**Alternativa con Postman.** Importe la [colección de 15 solicitudes](Postman/SegurosAuto.postman_collection.json) y ejecútela en orden sobre el catálogo inicial. La variable `base` apunta a `http://localhost:5050`. La colección guarda el ID para las siguientes consultas y deja una emisión en el historial por ejecución.

## Endpoints

### Pólizas

| Método | Ruta | Resultado |
| :--- | :--- | :--- |
| `POST` | `/api/polizas/emitir` | Registra una emisión completa y devuelve la póliza (201). |
| `GET` | `/api/polizas/{id}` | Devuelve cliente, vehículo y coberturas aplicadas (200). |
| `GET` | `/api/polizas` | Lista las emisiones desde la más reciente (200). |

### Catálogos

El CRUD básico se aplica a clientes y coberturas. Los vehículos se registran durante la emisión. Las pólizas emitidas quedan disponibles para consulta.

| Método | Clientes | Coberturas | Resultado |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/clientes` | `/api/coberturas` | Lista (200) |
| `GET` | `/api/clientes/{id}` | `/api/coberturas/{id}` | Detalle (200) |
| `POST` | `/api/clientes` | `/api/coberturas` | Registro creado (201) |
| `PUT` | `/api/clientes/{id}` | `/api/coberturas/{id}` | Registro actualizado (204) |
| `DELETE` | `/api/clientes/{id}` | `/api/coberturas/{id}` | Registro eliminado (204) |

### Cédula y RUC de Nicaragua

Al crear o editar un cliente, envíe `identificacion` como texto para conservar los ceros iniciales. La API admite los siguientes formatos de 14 caracteres, sin contar los guiones.

| Identificación | Formato | Ejemplo ficticio |
| :--- | :--- | :--- |
| Cédula o RUC de nacional con cédula | 3 cifras de municipio, fecha `DDMMAA`, 4 cifras consecutivas y una letra | `001-150595-9999K` o `0011505959999K` |
| RUC de persona jurídica | `J` y 13 dígitos | `J0001234567890` |
| RUC de nacional sin cédula | `N` y 13 dígitos | `N0001234567892` |
| RUC de extranjero residente | `R` y 13 dígitos | `R0001234567893` |
| RUC de extranjero no residente | `E` y 13 dígitos | `E0001234567894` |

La API comprueba la estructura y la fecha de la cédula, descarta el código municipal `000` y guarda la identificación en mayúsculas, sin guiones ni espacios exteriores. Enviar la misma cédula con otra presentación para un segundo cliente produce un conflicto (409).

La validación es de formato. No comprueba la asignación del municipio, el cálculo de la letra ni la existencia o vigencia del documento en registros oficiales.

Fuentes de referencia · [Ley de Identificación Ciudadana, art. 31](https://www.pgr.gob.ni/PDF/2024/GACETA/GACETA_18_01_2024.pdf#page=39) · [Presentación de la cédula ante la DGI](https://dgienlinea.dgi.gob.ni/seguridad/registro_usuario.php?opcion=2) · [Formatos de RUC publicados por la DGI](https://www.dgi.gob.ni/pdfNoticia/1715)

### Errores que se pueden comprobar

| Estado | Cómo reproducirlo |
| :--- | :--- |
| `400 Bad Request` | Enviar `coberturaIds: []`, repetir un ID o indicar un año fuera de rango. |
| `404 Not Found` | Consultar una póliza inexistente o emitir con un cliente o cobertura inexistente. |
| `409 Conflict` | Duplicar la identificación de un cliente o intentar eliminar una cobertura ya utilizada. |

## Modelo de datos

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

**¿Por qué guardar el monto aplicado?** Si el precio de Robo cambia de 150 a 300, la póliza del ejemplo debe seguir mostrando 150 por Robo y una prima de 350. Por eso `Coberturas.MontoCobertura` representa el precio vigente y `PolizaCoberturas.MontoAplicado` conserva el importe de la emisión junto con el nombre de la cobertura.

La clave compuesta `(PolizaId, CoberturaId)` impide duplicar una cobertura dentro de una póliza. El importe aplicado depende de esa combinación, lo que permite conservar el historial de forma compatible con la tercera forma normal.

### Decisiones y supuestos

- **Prima y suma asegurada.** El servidor suma los montos de las coberturas seleccionadas e ignora cualquier prima enviada por el consumidor. Se toma el valor comercial del vehículo como suma asegurada. Los importes son positivos, de tipo `decimal` y admiten hasta dos decimales.
- **Año del vehículo.** El prototipo acepta desde 1886 hasta el año siguiente al actual, ambos incluidos. El límite superior se calcula en UTC al validar cada solicitud para admitir modelos del próximo año sin actualizar datos ni migraciones.
- **Historial.** Cada emisión guarda los datos del vehículo tal como se declararon, incluso si la placa ya apareció antes. El cliente se consulta desde su registro actual. La fecha de emisión se registra en UTC y un índice único protege el número de póliza.
- **Transacción.** Una sola llamada a `SaveChangesAsync` guarda el vehículo, la póliza y sus coberturas. Si una operación falla, SQL Server revierte el conjunto.

### Recorrido de una solicitud

| Capa | Responsabilidad | Código |
| :--- | :--- | :--- |
| Controlador | Recibe la solicitud y devuelve el estado HTTP. | [PolizasController](SegurosAuto.Api/Controladores/PolizasController.cs) |
| Servicio | Valida las referencias, calcula la prima y prepara la emisión. | [ServicioPoliza](SegurosAuto.Api/Servicios/ServicioPoliza.cs) |
| Datos | Define las relaciones, restricciones y persistencia con EF Core. | [ContextoSeguros](SegurosAuto.Api/Datos/ContextoSeguros.cs) |

## Pruebas

Ejecute desde la raíz de la solución en una segunda terminal. Las pruebas inician su propio servidor.

```powershell
dotnet test
```

Las [pruebas de integración](SegurosAuto.Pruebas/PruebasIntegracion.cs) verifican la emisión, los límites del año, los catálogos, el historial, la numeración concurrente y las respuestas de Swagger. Crean y eliminan una base temporal de nombre aleatorio en LocalDB.

Para usar otro servidor de pruebas, defina `SQL_PRUEBAS` con una conexión que permita crear y eliminar bases. Si configuró la conexión de desarrollo en la misma terminal, puede reutilizarla con `$env:SQL_PRUEBAS = $env:ConnectionStrings__Seguros`. Las pruebas sustituyen el nombre de la base por uno temporal.

Para ejecutar únicamente la [prueba unitaria del cálculo de la prima](SegurosAuto.Pruebas/PruebasPrima.cs) sin SQL Server, utilice el filtro siguiente.

```powershell
dotnet test --filter FullyQualifiedName~PruebasPrima
```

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
