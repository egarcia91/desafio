using Banco.Application.Clientes;
using Banco.Application.Common;
using Banco.Application.Cuentas;
using Banco.Application.Situacion;
using Banco.Infrastructure.Bcra;
using Banco.Infrastructure.Caching;
using Banco.Infrastructure.Observability;
using Banco.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Banco.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ICorrelationIdAccessor, CorrelationIdAccessor>();

        // Persistencia
        DapperTypeHandlers.Registrar();
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.Seccion)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton<SqlExecutor>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<ICuentaRepository, CuentaRepository>();

        // Cache
        services.AddMemoryCache();
        services.AddOptions<CacheOptions>()
            .BindConfiguration(CacheOptions.Seccion)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<BloqueosPorCuit>();
        services.AddScoped<ISituacionCrediticiaProvider, CachedSituacionCrediticiaProvider>();

        services.AddBcra();

        services.AddHealthChecks()
            .AddCheck<SqliteHealthCheck>("sqlite")
            .AddCheck<BcraHealthCheck>("bcra")
            .AddCheck<CacheHealthCheck>("cache");

        return services;
    }
}
