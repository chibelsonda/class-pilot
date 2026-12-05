using Npgsql;
using NpgsqlTypes;

namespace ClassPilot.Api.Common.Data;

public static class CatalogQueryParameters
{
    public static void AddPage(
        NpgsqlCommand command,
        Guid schoolUuid,
        string? search,
        int page,
        int pageSize)
    {
        AddUuid(command, "school_uuid", schoolUuid);
        AddText(command, "search", search);
        AddInt(command, "page", page);
        AddInt(command, "page_size", pageSize);
    }

    public static void AddUuid(NpgsqlCommand command, string name, Guid? value) =>
        command.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Uuid)
        {
            Value = (object?)value ?? DBNull.Value
        });

    public static void AddText(NpgsqlCommand command, string name, string? value) =>
        command.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Text)
        {
            Value = (object?)value ?? DBNull.Value
        });

    public static void AddInt(NpgsqlCommand command, string name, int value) =>
        command.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Integer)
        {
            Value = value
        });

    public static void AddSmallint(NpgsqlCommand command, string name, short value) =>
        command.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Smallint)
        {
            Value = value
        });
}
