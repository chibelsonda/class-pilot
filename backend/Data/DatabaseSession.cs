using ClassPilot.Api.Common.Security;
using Npgsql;
using NpgsqlTypes;

namespace ClassPilot.Api.Data;

public interface IDatabaseSessionFactory
{
    Task<DatabaseSession> OpenAsync(AuthenticatedUser user, CancellationToken cancellationToken);
}

public sealed class DatabaseSessionFactory(NpgsqlDataSource dataSource) : IDatabaseSessionFactory
{
    public async Task<DatabaseSession> OpenAsync(
        AuthenticatedUser user,
        CancellationToken cancellationToken)
    {
        var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await using var command = new NpgsqlCommand(
                """
                select
                  set_config('request.jwt.claim.sub', @subject, true),
                  set_config('request.jwt.claim.role', @role, true),
                  set_config('request.jwt.claims', @claims, true);
                """,
                connection,
                transaction);
            command.Parameters.Add(new NpgsqlParameter("subject", NpgsqlDbType.Text)
            {
                Value = user.UserId.ToString()
            });
            command.Parameters.Add(new NpgsqlParameter("role", NpgsqlDbType.Text)
            {
                Value = user.Role
            });
            command.Parameters.Add(new NpgsqlParameter("claims", NpgsqlDbType.Text)
            {
                Value = user.ClaimsJson
            });
            await command.ExecuteNonQueryAsync(cancellationToken);

            return new DatabaseSession(connection, transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            await connection.DisposeAsync();
            throw;
        }
    }
}

public sealed class DatabaseSession(
    NpgsqlConnection connection,
    NpgsqlTransaction transaction) : IAsyncDisposable
{
    public NpgsqlCommand CreateCommand(string commandText)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = commandText;
        return command;
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
        => await transaction.CommitAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await transaction.DisposeAsync();
        await connection.DisposeAsync();
    }
}
