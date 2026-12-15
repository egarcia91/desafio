namespace Banco.Application.Common;

public sealed record Pagina<T>(IReadOnlyList<T> Items, int Numero, int Tamano, int Total)
{
    public int TotalPaginas => (int)Math.Ceiling(Total / (double)Tamano);
}
