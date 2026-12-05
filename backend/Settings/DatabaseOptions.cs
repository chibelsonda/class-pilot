namespace ClassPilot.Api.Settings;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public int CommandTimeoutSeconds { get; init; } = 10;
}
