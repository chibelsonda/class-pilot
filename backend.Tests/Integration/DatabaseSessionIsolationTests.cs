using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using Npgsql;

namespace ClassPilot.Api.Tests.Integration;

public sealed class DatabaseSessionIsolationTests
{
    [RequiresPostgresFact]
    public async Task Transaction_local_auth_context_does_not_leak_between_pooled_sessions()
    {
        var connectionString = Environment.GetEnvironmentVariable("CLASSPILOT_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The PostgreSQL integration test requires CLASSPILOT_TEST_CONNECTION_STRING.");
        }

        var connectionBuilder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            MaxPoolSize = 1,
            MinPoolSize = 0
        };
        await using var dataSource = NpgsqlDataSource.Create(connectionBuilder.ConnectionString);
        var sessionFactory = new DatabaseSessionFactory(dataSource);
        var firstUser = CreateUser("10000000-0000-4000-8000-000000000001");
        var secondUser = CreateUser("20000000-0000-4000-8000-000000000001");

        await using (var firstSession = await sessionFactory.OpenAsync(firstUser, CancellationToken.None))
        {
            await using var firstCommand = firstSession.CreateCommand(
                "select current_setting('request.jwt.claim.sub', true)");
            var subject = await firstCommand.ExecuteScalarAsync();
            Assert.Equal(firstUser.UserId.ToString(), subject);
            await firstSession.CommitAsync(CancellationToken.None);
        }

        await using (var secondSession = await sessionFactory.OpenAsync(secondUser, CancellationToken.None))
        {
            await using var secondCommand = secondSession.CreateCommand(
                """
                select
                  current_setting('request.jwt.claim.sub', true),
                  current_setting('request.jwt.claims', true)
                """);
            await using (var reader = await secondCommand.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                Assert.Equal(secondUser.UserId.ToString(), reader.GetString(0));
                Assert.DoesNotContain(firstUser.UserId.ToString(), reader.GetString(1), StringComparison.Ordinal);
            }
            await secondSession.CommitAsync(CancellationToken.None);
        }
    }

    private static AuthenticatedUser CreateUser(string userId)
    {
        var parsedUserId = Guid.Parse(userId);
        return new AuthenticatedUser(
            parsedUserId,
            $"{{\"sub\":\"{parsedUserId}\",\"role\":\"authenticated\"}}",
            "authenticated");
    }
}
