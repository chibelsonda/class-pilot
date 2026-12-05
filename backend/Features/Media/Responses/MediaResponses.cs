namespace ClassPilot.Api.Features.Media.Responses;

public sealed record MediaAssetResponse(
    Guid AssetUuid,
    string ContentType,
    long SizeBytes);

public sealed record MediaFileResult(
    Stream Content,
    string ContentType,
    long SizeBytes);
