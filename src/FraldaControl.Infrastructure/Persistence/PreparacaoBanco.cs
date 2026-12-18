using Microsoft.Data.Sqlite;

namespace FraldaControl.Infrastructure.Persistence;

public static class PreparacaoBanco
{
    /// <summary>Cria o diretório do arquivo SQLite quando a connection string aponta para um caminho absoluto.</summary>
    public static void GarantirDiretorioDoBanco(string connectionString)
    {
        var caminhoArquivo = ObterCaminhoArquivo(connectionString);
        if (caminhoArquivo is null)
        {
            return;
        }

        var diretorio = Path.GetDirectoryName(caminhoArquivo);
        if (!string.IsNullOrWhiteSpace(diretorio))
        {
            Directory.CreateDirectory(diretorio);
        }
    }

    /// <summary>Indica se o arquivo SQLite configurado já existe.</summary>
    public static bool BancoExiste(string connectionString)
    {
        var caminhoArquivo = ObterCaminhoArquivo(connectionString);
        return caminhoArquivo is not null && File.Exists(caminhoArquivo);
    }

    /// <summary>Resolve o caminho do arquivo SQLite; retorna nulo para bancos em memória ou URIs.</summary>
    public static string? ObterCaminhoArquivo(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        var origem = builder.DataSource;

        if (string.IsNullOrWhiteSpace(origem)
            || origem.Equals(":memory:", StringComparison.OrdinalIgnoreCase)
            || origem.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Path.GetFullPath(origem);
    }
}