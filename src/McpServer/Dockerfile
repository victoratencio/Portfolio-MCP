# Contexto de build: la raíz del repo (docker build -f src/McpServer/Dockerfile .)
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Contracts/Contracts.csproj src/Contracts/
COPY src/McpServer/McpServer.csproj src/McpServer/
RUN dotnet restore src/McpServer/McpServer.csproj
COPY src/Contracts/ src/Contracts/
COPY src/McpServer/ src/McpServer/
RUN dotnet publish src/McpServer/McpServer.csproj -c Release --no-restore -o /app

# La misma imagen base que usa la API.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# Escucha en 8080, o en PORT si la plataforma la define.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Portfolio.McpServer.dll"]
