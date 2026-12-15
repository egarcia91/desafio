using Banco.Application.Clientes;
using Banco.Domain.Clientes;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Banco.Api.Endpoints;

public static class ClienteEndpoints
{
    public static void MapClientes(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clientes").WithTags("Clientes");

        grupo.MapGet("/", Listar).WithSummary("Listado de clientes");
        grupo.MapGet("/{cuit}", Obtener).WithSummary("Cliente por CUIT, con sus cuentas y su situación en el BCRA")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<ClienteDto>>> Listar(ClienteService servicio, CancellationToken ct) =>
        TypedResults.Ok(await servicio.ListarAsync(ct));

    private static async Task<Results<Ok<ClienteDetalleDto>, ProblemHttpResult>> Obtener(
        string cuit, ClienteService servicio, CancellationToken ct)
    {
        if (!Cuit.TryParse(cuit, out var valido))
            return TypedResults.Problem(
                title: "CUIT inválido",
                detail: "Debe tener 11 dígitos y un dígito verificador correcto.",
                statusCode: StatusCodes.Status400BadRequest);

        return await servicio.ObtenerAsync(valido, ct) is { } cliente
            ? TypedResults.Ok(cliente)
            : TypedResults.Problem(title: "Cliente no encontrado", statusCode: StatusCodes.Status404NotFound);
    }
}
