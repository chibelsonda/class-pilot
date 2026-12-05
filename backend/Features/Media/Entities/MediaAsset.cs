namespace ClassPilot.Api.Features.Media.Entities;

public static class MediaAssetKinds
{
    public const string SchoolLogo = "school_logo";
    public const string TeacherPhoto = "teacher_photo";
}

public sealed class MediaAsset
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public string Kind { get; set; } = string.Empty;

    public Guid OwnerUuid { get; set; }

    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string Sha256 { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
