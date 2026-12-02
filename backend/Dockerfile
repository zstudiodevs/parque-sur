# API y migrador en Release. Targets: "migrator" (aplica las migraciones y termina) y "api" (ASP.NET Core).
# "api" es la última etapa: es la que se construye sin --target (Render).
# Contexto de build: backend/

ARG DOTNET_VERSION=10.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish ParqueSur.API/ParqueSur.API.csproj -c Release -o /out/api /p:UseAppHost=false \
    && dotnet publish ParqueSur.Migrator/ParqueSur.Migrator.csproj -c Release -o /out/migrator /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:${DOTNET_VERSION} AS migrator
WORKDIR /app
COPY --from=build /out/migrator .
ENV DOTNET_ENVIRONMENT=Production
USER $APP_UID
ENTRYPOINT ["dotnet", "ParqueSur.Migrator.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS api
WORKDIR /app
COPY --from=build /out/api .
# GC de estación de trabajo: menos memoria (Render free tiene 512 MB)
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
EXPOSE 8080
# Usuario sin privilegios que traen las imágenes de .NET
USER $APP_UID
ENTRYPOINT ["dotnet", "ParqueSur.API.dll"]
