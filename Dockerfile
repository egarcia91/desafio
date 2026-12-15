# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /repo

# Primero solo lo que define las dependencias: esta capa se reutiliza mientras no cambien los paquetes.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Banco.Domain/*.csproj src/Banco.Domain/
COPY src/Banco.Application/*.csproj src/Banco.Application/
COPY src/Banco.Infrastructure/*.csproj src/Banco.Infrastructure/
COPY src/Banco.Api/*.csproj src/Banco.Api/
RUN dotnet restore src/Banco.Api/Banco.Api.csproj

COPY database/ database/
COPY src/ src/
RUN dotnet publish src/Banco.Api/Banco.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
COPY --from=build /app ./

# Únicas carpetas donde escribe el usuario sin privilegios: la base (volumen) y los logs.
RUN mkdir -p /data /app/logs && chown $APP_UID /data /app/logs
VOLUME /data
USER $APP_UID

EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s \
    CMD wget -q -O /dev/null http://127.0.0.1:8080/health || exit 1

ENTRYPOINT ["dotnet", "Banco.Api.dll"]
