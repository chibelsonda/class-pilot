namespace ClassPilot.Api.Settings;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string RootPath { get; set; } = "storage";

    public long MaxFileSizeBytes { get; set; } = 2 * 1024 * 1024;
}
