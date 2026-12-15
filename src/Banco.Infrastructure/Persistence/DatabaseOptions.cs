using System.ComponentModel.DataAnnotations;

namespace Banco.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string Seccion = "DatabaseOptions";

    [Required]
    public string ConnectionString { get; init; } = "";
}
