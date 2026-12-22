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
| `scripts` | Prueba de conexión, deploy a Render y smoke test. |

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

- `ci.yml`: compila y ejecuta los tests. En los PR también construye las imágenes.
- `deploy.yml`: en cada push a `main` corre el CI, publica las imágenes en GHCR, las despliega en Render (primero la API, después el MCP) y ejecuta un smoke test de punta a punta. El deploy se saltea si faltan los IDs de los servicios.
- `check-db.yml`: manual. Prueba la conexión con la base.

### Secrets y variables en GitHub

Secrets del environment `production`:

| Secret | Uso |
|---|---|
| `DB_CONNECTION_STRING` | Conexión de la API a SQL Server |
| `INTERNAL_API_KEY` | Clave entre el MCP server y la API |
| `RENDER_API_KEY` | Cargar variables y desplegar en Render |

Variables del repositorio (no del environment):

| Variable | Ejemplo |
|---|---|
| `RENDER_API_SERVICE_ID` | `srv-...` |
| `RENDER_MCP_SERVICE_ID` | `srv-...` |
| `RENDER_API_URL` | `https://portfolio-api-xxxx.onrender.com` |
| `RENDER_MCP_URL` | `https://portfolio-mcp-xxxx.onrender.com` |

GitHub es la única fuente de estos valores: el deploy los copia a Render, así que no hay que editarlos en su panel.
