namespace ClassPilot.Api.Features.Imports.Entities;

public sealed class ImportError
{
    public long ImportJobId { get; set; }
    public long SchoolId { get; set; }
    public int RowNumber { get; set; }
    public string? FieldName { get; set; }
    public string Message { get; set; } = string.Empty;
    public string RowData { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }
    public ImportJob ImportJob { get; set; } = null!;
}
