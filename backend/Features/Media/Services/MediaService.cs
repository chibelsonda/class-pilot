using System.Net;
using System.Security.Cryptography;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Common.Storage;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Media.Entities;
using ClassPilot.Api.Features.Media.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using ClassPilot.Api.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClassPilot.Api.Features.Media.Services;

public sealed class MediaService(
    AppDbContext dbContext,
    TenantDbAccess tenant,
    IFileStorage fileStorage,
    IOptions<StorageOptions> storageOptions,
    ILogger<MediaService> logger)
{
    private readonly long maxFileSizeBytes = storageOptions.Value.MaxFileSizeBytes;

    public async Task<MediaAssetResponse> UploadSchoolLogoAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var school = await RequireManagedSchoolAsync(user, schoolUuid, cancellationToken);
        return await ReplaceAsync(
            school.Id,
            schoolUuid,
            MediaAssetKinds.SchoolLogo,
            school.LogoAssetUuid,
            file,
            assetUuid => school.LogoAssetUuid = assetUuid,
            cancellationToken);
    }

    public async Task DeleteSchoolLogoAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var school = await RequireManagedSchoolAsync(user, schoolUuid, cancellationToken);
        await DeleteAsync(
            school.Id,
            MediaAssetKinds.SchoolLogo,
            school.Uuid,
            school.LogoAssetUuid,
            assetUuid => school.LogoAssetUuid = assetUuid,
            cancellationToken);
    }

    public async Task<MediaAssetResponse> UploadTeacherPhotoAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid teacherUuid,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var school = await RequireManagedSchoolAsync(user, schoolUuid, cancellationToken);
        var teacher = await dbContext.Teachers
            .SingleOrDefaultAsync(candidate =>
                candidate.SchoolId == school.Id
                && candidate.Uuid == teacherUuid
                && candidate.ArchivedAt == null,
                cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.", HttpStatusCode.NotFound);

        return await ReplaceAsync(
            school.Id,
            schoolUuid,
            MediaAssetKinds.TeacherPhoto,
            teacher.PhotoAssetUuid,
            file,
            assetUuid => teacher.PhotoAssetUuid = assetUuid,
            cancellationToken,
            teacherUuid);
    }

    public async Task DeleteTeacherPhotoAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid teacherUuid,
        CancellationToken cancellationToken)
    {
        var school = await RequireManagedSchoolAsync(user, schoolUuid, cancellationToken);
        var teacher = await dbContext.Teachers
            .SingleOrDefaultAsync(candidate =>
                candidate.SchoolId == school.Id
                && candidate.Uuid == teacherUuid
                && candidate.ArchivedAt == null,
                cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.", HttpStatusCode.NotFound);

        await DeleteAsync(
            school.Id,
            MediaAssetKinds.TeacherPhoto,
            teacher.Uuid,
            teacher.PhotoAssetUuid,
            assetUuid => teacher.PhotoAssetUuid = assetUuid,
            cancellationToken);
    }

    public async Task<MediaFileResult> OpenAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid assetUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var asset = await dbContext.MediaAssets
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate =>
                candidate.SchoolId == schoolId
                && candidate.Uuid == assetUuid
                && candidate.DeletedAt == null,
                cancellationToken)
            ?? throw new AppException("Media asset was not found.", HttpStatusCode.NotFound);

        var stream = await fileStorage.OpenReadAsync(asset.StorageKey, cancellationToken)
            ?? throw new AppException("Media asset content was not found.", HttpStatusCode.NotFound);
        return new MediaFileResult(stream, asset.ContentType, asset.SizeBytes);
    }

    private async Task<MediaAssetResponse> ReplaceAsync(
        long schoolId,
        Guid schoolUuid,
        string kind,
        Guid? previousAssetUuid,
        IFormFile? file,
        Action<Guid> assignAssetUuid,
        CancellationToken cancellationToken,
        Guid? teacherUuid = null)
    {
        var prepared = await PrepareAsync(file, cancellationToken);
        var assetUuid = Guid.NewGuid();
        var storageKey = BuildStorageKey(schoolUuid, kind, assetUuid, teacherUuid, prepared.Extension);
        var previousAsset = previousAssetUuid.HasValue
            ? await dbContext.MediaAssets.SingleOrDefaultAsync(asset =>
                asset.SchoolId == schoolId
                && asset.Uuid == previousAssetUuid.Value
                && asset.DeletedAt == null,
                cancellationToken)
            : null;

        try
        {
            await using (prepared.Content)
            {
                await fileStorage.SaveAsync(storageKey, prepared.Content, cancellationToken);
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var now = DateTime.UtcNow;
            if (previousAsset is not null) previousAsset.DeletedAt = now;
            dbContext.MediaAssets.Add(new MediaAsset
            {
                Uuid = assetUuid,
                SchoolId = schoolId,
                Kind = kind,
                OwnerUuid = teacherUuid ?? schoolUuid,
                StorageKey = storageKey,
                ContentType = prepared.ContentType,
                SizeBytes = prepared.SizeBytes,
                Sha256 = prepared.Sha256,
                CreatedAt = now
            });
            assignAssetUuid(assetUuid);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await fileStorage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }

        if (previousAsset is not null)
        {
            try
            {
                await fileStorage.DeleteAsync(previousAsset.StorageKey, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Unable to delete replaced media asset {MediaAssetUuid}.",
                    previousAsset.Uuid);
            }
        }

        return new MediaAssetResponse(assetUuid, prepared.ContentType, prepared.SizeBytes);
    }

    private async Task DeleteAsync(
        long schoolId,
        string kind,
        Guid ownerUuid,
        Guid? assetUuid,
        Action<Guid?> clearAssetUuid,
        CancellationToken cancellationToken)
    {
        if (!assetUuid.HasValue)
        {
            clearAssetUuid(null);
            return;
        }

        var asset = await dbContext.MediaAssets.SingleOrDefaultAsync(candidate =>
            candidate.SchoolId == schoolId
            && candidate.Kind == kind
            && candidate.OwnerUuid == ownerUuid
            && candidate.Uuid == assetUuid.Value
            && candidate.DeletedAt == null,
            cancellationToken);
        if (asset is null)
        {
            clearAssetUuid(null);
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        asset.DeletedAt = DateTime.UtcNow;
        clearAssetUuid(null);
        await dbContext.SaveChangesAsync(cancellationToken);
        try
        {
            await fileStorage.DeleteAsync(asset.StorageKey, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to delete media asset {MediaAssetUuid} content.",
                asset.Uuid);
        }
    }

    private async Task<School> RequireManagedSchoolAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken) =>
        await dbContext.Schools
            .SingleOrDefaultAsync(school =>
                school.Uuid == schoolUuid
                && (school.Status == "active" || school.Status == "inactive")
                && school.Memberships.Any(membership =>
                    membership.User.Uuid == user.UserId
                    && membership.Status == "active"
                    && membership.MembershipRoles.Any(role =>
                        role.Role.Code == "school_administrator")),
                cancellationToken)
        ?? throw new AppException(
            "You are not authorized to manage media for this school.",
            HttpStatusCode.Forbidden);

    private async Task<PreparedMedia> PrepareAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length <= 0)
        {
            throw new AppException("A media file is required.");
        }

        if (file.Length > maxFileSizeBytes)
        {
            throw new AppException("Media files must be 2 MB or smaller.");
        }

        await using var input = file.OpenReadStream();
        var content = new MemoryStream((int)file.Length);
        await input.CopyToAsync(content, cancellationToken);
        if (content.Length > maxFileSizeBytes)
        {
            content.Dispose();
            throw new AppException("Media files must be 2 MB or smaller.");
        }

        content.Position = 0;
        var detected = await DetectTypeAsync(content, cancellationToken);
        if (!string.IsNullOrWhiteSpace(file.ContentType)
            && !string.Equals(file.ContentType, detected.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            content.Dispose();
            throw new AppException("The uploaded media content type is invalid.");
        }

        content.Position = 0;
        var hash = await SHA256.HashDataAsync(content, cancellationToken);
        content.Position = 0;
        return new PreparedMedia(
            content,
            detected.ContentType,
            detected.Extension,
            content.Length,
            Convert.ToHexString(hash).ToLowerInvariant());
    }

    private static async Task<DetectedMediaType> DetectTypeAsync(
        Stream content,
        CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = await content.ReadAsync(header.AsMemory(), cancellationToken);
        content.Position = 0;
        if (read >= 3 && header.AsSpan(0, 3).SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return new DetectedMediaType("image/jpeg", "jpg");
        }

        if (read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return new DetectedMediaType("image/png", "png");
        }

        if (read >= 12
            && header[..4].SequenceEqual("RIFF"u8)
            && header[8..12].SequenceEqual("WEBP"u8))
        {
            return new DetectedMediaType("image/webp", "webp");
        }

        throw new AppException("Only JPEG, PNG, and WebP images are supported.");
    }

    private static string BuildStorageKey(
        Guid schoolUuid,
        string kind,
        Guid assetUuid,
        Guid? teacherUuid,
        string extension) => kind == MediaAssetKinds.SchoolLogo
        ? $"schools/{schoolUuid:D}/branding/{assetUuid:D}/original.{extension}"
        : $"schools/{schoolUuid:D}/teachers/{teacherUuid:D}/{assetUuid:D}/original.{extension}";

    private sealed record PreparedMedia(
        Stream Content,
        string ContentType,
        string Extension,
        long SizeBytes,
        string Sha256);

    private sealed record DetectedMediaType(string ContentType, string Extension);
}
