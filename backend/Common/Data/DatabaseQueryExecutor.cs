using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using Npgsql;

namespace ClassPilot.Api.Common.Data;

public sealed class DatabaseQueryExecutor(IDatabaseSessionFactory databaseSessions)
{
    public async Task<T> QuerySingleAsync<T>(
        AuthenticatedUser user,
        string sql,
        Action<NpgsqlCommand> configureCommand,
        Func<NpgsqlDataReader, T> map,
        CancellationToken cancellationToken)
    {
        await using var session = await databaseSessions.OpenAsync(user, cancellationToken);
        await using var command = session.CreateCommand(sql);
        configureCommand(command);

        T result;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("The database mutation returned no data.");
            }

            result = map(reader);
        }

        await session.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<PagedResponse<T>> QueryPageAsync<T>(
        AuthenticatedUser user,
        string sql,
        Action<NpgsqlCommand> configureCommand,
        Func<NpgsqlDataReader, T> map,
        CancellationToken cancellationToken)
    {
        await using var session = await databaseSessions.OpenAsync(user, cancellationToken);
        await using var command = session.CreateCommand(sql);
        configureCommand(command);

        var items = new List<T>();
        long total = 0;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                total = reader.GetFieldValue<long>(reader.FieldCount - 1);
                items.Add(map(reader));
            }
        }

        await session.CommitAsync(cancellationToken);
        return new PagedResponse<T>(items, total);
    }

    public async Task ExecuteAsync(
        AuthenticatedUser user,
        string sql,
        Action<NpgsqlCommand> configureCommand,
        CancellationToken cancellationToken)
    {
        await using var session = await databaseSessions.OpenAsync(user, cancellationToken);
        await using var command = session.CreateCommand(sql);
        configureCommand(command);
        await command.ExecuteScalarAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
    }
}
