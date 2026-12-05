using System.Text.Json;

namespace ClassPilot.Api.Features.Imports.Responses;

public sealed record ImportJobResponse(
    Guid Uuid,
    string ResourceType,
    string FileName,
    string Status,
    int RowCount,
    int ImportedCount,
    int ErrorCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);

public sealed record ImportErrorResponse(
    int RowNumber,
    string? FieldName,
    string Message,
    IReadOnlyDictionary<string, JsonElement> RowData);

public sealed record ImportResultResponse(
    Guid JobUuid,
    string Status,
    int RowCount,
    int ImportedCount,
    int ErrorCount,
    IReadOnlyList<ImportErrorResponse> Errors);
