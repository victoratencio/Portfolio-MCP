# Portfolio MCP

Servidor MCP en .NET 11 que consulta una API en .NET 11 con SQL Server.

```
Cliente MCP --HTTPS--> McpServer --HTTPS + API key--> Api --TLS--> SQL Server
```

| Carpeta | Contenido |
|---|---|
| `src/Api` | API REST. Es la única que accede a la base. |
| `src/McpServer` | Servidor MCP (Streamable HTTP, stateless) en `/mcp`. |
| `src/Contracts` | DTOs compartidos entre ambos. |
| `scripts/check-db.cs` | Prueba de conexión a SQL Server. |

## Desarrollo local

Requiere el SDK de .NET 11 y, en Windows, SQL Server LocalDB.

```powershell
dotnet run --project src/Api
dotnet run --project src/McpServer
dotnet test
```

La API queda en `http://localhost:5080` (documentación en `/scalar`) y el MCP en `http://localhost:5090/mcp`.

En Windows conviene clonar el repo en una ruta corta, como `C:\dev\portfolio-mcp`: las rutas de más de 260 caracteres hacen fallar la compilación.

## Configuración

| Servicio | Variable | Uso |
|---|---|---|
| Api | `ConnectionStrings__DefaultConnection` | SQL Server |
| Api | `Security__ApiKey` | Clave que exige a quien la llama |
| McpServer | `PortfolioApi__BaseUrl` | URL de la API (https) |
| McpServer | `PortfolioApi__ApiKey` | La misma clave que `Security__ApiKey` |
| Ambos | `PORT` | La define Render |

Ningún secreto va en el repo ni en las imágenes. Si falta una variable, el servicio no arranca.

## Workflows

- `ci.yml`: compila, ejecuta los tests y construye las imágenes en cada PR.
- `check-db.yml`: manual. Prueba la conexión con el secret `DB_CONNECTION_STRING` del environment `production`.
