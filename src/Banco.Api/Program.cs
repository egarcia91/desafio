using System.Text.Json.Serialization;
using Banco.Api;
using Banco.Api.Endpoints;
using Banco.Api.Middleware;
using Banco.Application.Clientes;
using Banco.Application.Cuentas;
using Banco.Infrastructure;
using Banco.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((sp, config) => config
    .ReadFrom.Configuration(sp.GetRequiredService<IConfiguration>())
    .ReadFrom.Services(sp)
    .Enrich.FromLogContext()
    // Solo aplica fuera de un request (arranque, apagado): el valor del LogContext tiene prioridad.
    .Enrich.WithProperty("CorrelationId", "sin-request"));

builder.Services.AddInfrastructure();
builder.Services.AddScoped<ClienteService>();
builder.Services.AddScoped<CuentaService>();

builder.Services.AddOptions<HttpLoggingOptions>().BindConfiguration(HttpLoggingOptions.Seccion);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = contexto =>
    contexto.ProblemDetails.Extensions["correlationId"] = contexto.HttpContext.TraceIdentifier);
builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// En Development, por defecto, un parámetro inválido lanza una excepción en lugar de responder 400.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

if (args.Contains("--init-db"))
{
    await app.Services.GetRequiredService<DatabaseInitializer>()
        .EjecutarAsync(Path.Combine(AppContext.BaseDirectory, "database"));
    return;
}

// El orden importa: el Correlation ID va primero para que todo lo que sigue lo tenga en sus logs.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapClientes();
app.MapCuentas();
app.MapHealth();

await app.RunAsync();
