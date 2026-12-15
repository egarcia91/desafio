using Banco.Application.Cuentas;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Banco.Api.Endpoints;

public static class CuentaEndpoints
{
    public static void MapCuentas(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/cuentas/{id:int}", Obtener)
            .WithTags("Cuentas")
            .WithSummary("Datos de una cuenta y sus movimientos, del más reciente al más antiguo")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<Ok<CuentaDetalleDto>, ProblemHttpResult>> Obtener(
        int id, CuentaService servicio, CancellationToken ct, int pagina = 1, int tamano = 50)
    {
        if (pagina < 1 || tamano is < 1 or > CuentaService.TamanoMaximo)
            return TypedResults.Problem(
                title: "Paginación inválida",
                detail: $"pagina debe ser mayor a 0 y tamano debe estar entre 1 y {CuentaService.TamanoMaximo}.",
                statusCode: StatusCodes.Status400BadRequest);

        return await servicio.ObtenerAsync(id, pagina, tamano, ct) is { } cuenta
            ? TypedResults.Ok(cuenta)
            : TypedResults.Problem(title: "Cuenta no encontrada", statusCode: StatusCodes.Status404NotFound);
    }
}
