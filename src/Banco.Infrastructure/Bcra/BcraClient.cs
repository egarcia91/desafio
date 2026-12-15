using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banco.Application.Situacion;
using Banco.Domain.Clientes;
using Banco.Domain.Situacion;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Banco.Infrastructure.Bcra;

/// <summary>
/// Cliente tipado de la Central de Deudores. Traduce el protocolo HTTP y las excepciones de
/// resiliencia a términos de la aplicación, que no conoce ni HttpClient ni Polly.
/// </summary>
public sealed class BcraClient(HttpClient http) : IBcraClient
{
    public async Task<SituacionCrediticia?> ConsultarDeudasAsync(Cuit cuit, CancellationToken ct)
    {
        try
        {
            using var respuesta = await http.GetAsync($"centraldedeudores/v1.0/deudas/{cuit.Valor}", ct);

            // Para el BCRA, 404 significa "sin deudas registradas". Es una respuesta válida, no una falla.
            if (respuesta.StatusCode == HttpStatusCode.NotFound)
                return null;

            if (!respuesta.IsSuccessStatusCode)
                throw new BcraNoDisponibleException($"El BCRA respondió HTTP {(int)respuesta.StatusCode}");

            var cuerpo = await respuesta.Content.ReadFromJsonAsync<BcraRespuesta>(ct);

            return cuerpo?.Results?.ADominio()
                ?? throw new BcraNoDisponibleException("El BCRA respondió sin resultados");
        }
        catch (BrokenCircuitException ex)
        {
            throw new BcraNoDisponibleException("Circuito abierto: no se llamó al BCRA", ex);
        }
        catch (TimeoutRejectedException ex)
        {
            throw new BcraNoDisponibleException("El BCRA no respondió a tiempo", ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new BcraNoDisponibleException("El BCRA no respondió a tiempo", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new BcraNoDisponibleException("No se pudo conectar con el BCRA", ex);
        }
        catch (JsonException ex)
        {
            throw new BcraNoDisponibleException("El BCRA respondió con un formato inesperado", ex);
        }
    }
}
