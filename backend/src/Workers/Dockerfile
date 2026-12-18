# Imagem do Workers (jobs do Quartz.NET, seção 7.3). O contexto do build é a pasta backend/:
#   docker build -f src/Workers/Dockerfile -t devmania-workers backend
# Sem porta: o Workers só fala com o MySQL. As tabelas QRTZ_ o próprio Quartz cria ao subir.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaura primeiro só com os .csproj, para o cache do Docker reaproveitar os pacotes.
COPY src/Domain/DevMania.Domain.csproj src/Domain/
COPY src/Application/DevMania.Application.csproj src/Application/
COPY src/Infrastructure/DevMania.Infrastructure.csproj src/Infrastructure/
COPY src/Workers/DevMania.Workers.csproj src/Workers/
RUN dotnet restore src/Workers/DevMania.Workers.csproj

COPY src/ src/
RUN dotnet publish src/Workers/DevMania.Workers.csproj \
    --configuration Release --no-restore --output /app /p:UseAppHost=false

# Imagem aspnet (e não runtime): a Infrastructure usa o Identity do ASP.NET Core.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV DOTNET_NOLOGO=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=true

COPY --from=build /app .

USER $APP_UID

ENTRYPOINT ["dotnet", "DevMania.Workers.dll"]
