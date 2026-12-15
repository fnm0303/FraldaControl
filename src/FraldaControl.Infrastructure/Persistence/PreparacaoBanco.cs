using Microsoft.Data.Sqlite;

namespace FraldaControl.Infrastructure.Persistence;

public static class PreparacaoBanco
{
    /// <summary>Cria o diretório do arquivo SQLite quando a connection string aponta para um caminho absoluto.</summary>
    public static void GarantirDiretorioDoBanco(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        var origem = builder.DataSource;

        if (string.IsNullOrWhiteSpace(origem)
            || origem.Equals(":memory:", StringComparison.OrdinalIgnoreCase)
            || origem.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var diretorio = Path.GetDirectoryName(Path.GetFullPath(origem));
        if (!string.IsNullOrWhiteSpace(diretorio))
        {
            Directory.CreateDirectory(diretorio);
        }
    }
}