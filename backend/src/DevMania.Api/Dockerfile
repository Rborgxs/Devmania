# Imagem da API (REST + hubs do SignalR). O contexto do build é a pasta backend/:
#   docker build -f src/DevMania.Api/Dockerfile -t devmania-api backend
# As migrations não rodam aqui: o pipeline aplica o migration bundle antes de subir (seção 15.4).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaura primeiro só com os .csproj, para o cache do Docker reaproveitar os pacotes.
COPY src/DevMania.Domain/DevMania.Domain.csproj src/DevMania.Domain/
COPY src/DevMania.Application/DevMania.Application.csproj src/DevMania.Application/
COPY src/DevMania.Infrastructure/DevMania.Infrastructure.csproj src/DevMania.Infrastructure/
COPY src/DevMania.Api/DevMania.Api.csproj src/DevMania.Api/
RUN dotnet restore src/DevMania.Api/DevMania.Api.csproj

COPY src/ src/
RUN dotnet publish src/DevMania.Api/DevMania.Api.csproj \
    --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_NOLOGO=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=true

COPY --from=build /app .

# Serilog grava em /app/logs (volume no compose); o usuário sem privilégios precisa escrever ali.
RUN mkdir -p /app/logs && chown -R "$APP_UID" /app/logs
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "DevMania.Api.dll"]
