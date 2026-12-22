using System.Text.Json.Serialization;
using DevMania.Api.Dev;
using DevMania.Api.Errors;
using DevMania.Api.Health;
using DevMania.Api.Realtime;
using DevMania.Api.Security;
using DevMania.Application;
using DevMania.Application.Abstractions;
using DevMania.Infrastructure;
using DevMania.Infrastructure.Data;
using DevMania.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---------- Logs (Serilog, configurado no appsettings) ----------
builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// ---------- Camadas ----------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, isDevelopment: builder.Environment.IsDevelopment());

// ---------- Autenticação JWT ----------
builder.Services.AddOptions<JwtOptions>()
    .Validate(o => System.Text.Encoding.UTF8.GetByteCount(o.Key) >= 32,
        "Jwt:Key ausente ou curta demais (mínimo de 32 bytes). Configure com dotnet user-secrets ou a variável Jwt__Key.")
    .ValidateOnStart();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        var settings = jwt.Value;
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = settings.Issuer,
            ValidAudience = settings.Audience,
            IssuerSigningKey = settings.SigningKey(),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = JwtRegisteredClaimNames.UniqueName
        };

        // O WebSocket do SignalR não manda cabeçalhos: o token vem na query (access_token), só nos hubs.
        bearer.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
            // Trocar a senha, sair de todos os dispositivos ou excluir a conta muda o SecurityStamp: o token antigo cai.
            OnTokenValidated = async context =>
            {
                if (!await SessionStamp.IsCurrentAsync(context.Principal, context.HttpContext.RequestServices, context.HttpContext.RequestAborted))
                {
                    context.Fail("Sessão encerrada.");
                }
            }
        };
    });

builder.Services.AddGameAuthorization();
builder.Services.AddMemoryCache();

// ---------- Tempo real: duelo e matchmaking ----------
builder.Services
    .AddSignalR(options => options.AddFilter<GameHubFilter>())
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<GameHubFilter>();
builder.Services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
builder.Services.AddSingleton<DuelConnectionTracker>();
builder.Services.AddSingleton<IDuelNotifier, DuelHubNotifier>();
builder.Services.AddSingleton<IMatchmakingNotifier, MatchmakingHubNotifier>();
builder.Services.AddSingleton<IGuildNotifier, GuildHubNotifier>();
builder.Services.AddSingleton<IValidationScheduler, BackgroundValidationScheduler>();
builder.Services.AddLiveDuels();
builder.Services.AddHostedService<MatchmakingWorker>();
builder.Services.AddHostedService<DuelClockWorker>();

// ---------- MVC, erros e validação ----------
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Os endpoints mínimos (atalhos do Development) usam as mesmas opções de JSON.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Dados inválidos",
            Detail = "Confira os campos destacados."
        };
        problem.Extensions["code"] = "validation_error";
        // Não é ObjectResult: o [Produces("application/json")] dos controllers trocaria o tipo de conteúdo.
        return new ValidationProblemResult(problem);
    };
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GameExceptionHandler>();
builder.Services.AddGameRateLimiting(builder.Configuration);

// ---------- CORS (origens do front por ambiente) ----------
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// ---------- Proxy reverso (Nginx na VPS) ----------
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    if (builder.Configuration.GetValue("ForwardedHeaders:TrustAllProxies", false))
    {
        // Só ligar quando a API não for alcançável a não ser pelo Nginx (rede interna do Docker).
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }
});

// ---------- Health checks ----------
builder.Services.AddHealthChecks()
    .AddCheck("api", () => HealthCheckResult.Healthy("API no ar."), tags: ["live"])
    .AddDbContextCheck<DevManiaDbContext>("mysql", failureStatus: HealthStatus.Unhealthy)
    .AddCheck<SandboxHealthCheck>("sandbox", failureStatus: HealthStatus.Degraded);

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DevMania API",
        Version = "v1",
        Description = "API do DevMania: autenticação, perfil, Prática, colocação e partidas. O duelo ao vivo e a fila usam os hubs " +
            "SignalR /hubs/duel, /hubs/matchmaking e /hubs/world (token na query access_token). Os textos para o jogador estão em português."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole o accessToken devolvido por /api/v1/auth/login."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

if (app.Configuration.GetValue("Swagger:Enabled", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "DevMania API v1");
        options.DocumentTitle = "DevMania API";
    });
}

if (app.Configuration.GetValue("HttpsRedirection:Enabled", false))
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Virada de semana manual e crédito de teste: só no Development.
if (DevEndpoints.IsEnabled(app.Environment))
{
    app.MapDevEndpoints();
}
app.MapHub<MatchmakingHub>("/hubs/matchmaking");
app.MapHub<DuelHub>("/hubs/duel");
app.MapHub<WorldHub>("/hubs/world");
app.MapHub<GuildHub>("/hubs/guild");
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthResponseWriter.WriteAsync,
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

app.Run();

public partial class Program;
