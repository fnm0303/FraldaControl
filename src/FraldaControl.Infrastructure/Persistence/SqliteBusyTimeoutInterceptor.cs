using System.Data.Common;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FraldaControl.Infrastructure.Persistence;

/// <summary>
/// Aplica <c>PRAGMA busy_timeout = 5000</c> em cada conexão SQLite aberta,
/// conforme a DT-12, para aguardar locks antes de retornar <c>SQLITE_BUSY</c>.
/// </summary>
public sealed class SqliteBusyTimeoutInterceptor : DbConnectionInterceptor
{
    private const string ComandoBusyTimeout = "PRAGMA busy_timeout = 5000;";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var comando = connection.CreateCommand();
        comando.CommandText = ComandoBusyTimeout;
        comando.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        using var comando = connection.CreateCommand();
        comando.CommandText = ComandoBusyTimeout;
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }
}