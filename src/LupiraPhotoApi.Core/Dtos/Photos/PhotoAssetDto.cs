using LupiraPhotoApi.Core.Domain;

namespace LupiraPhotoApi.Core.Dtos.Photos;

public sealed class PhotoAssetDto
{
    public required Guid Id { get; set; }

    public required AssetKind Kind { get; set; }

    public required AssetStatus Status { get; set; }

    public required DateTimeOffset TakenAt { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public required GeotagSource GeotagSource { get; set; }

    /// <summary>How well the position is known; null without one.</summary>
    public required LocationCertainty? LocationCertainty { get; set; }

    /// <summary>The radius the true spot likely lies within, when known.</summary>
    public required double? LocationUncertaintyM { get; set; }

    /// <summary>Seconds between the capture and the evidence a derived position rests on.</summary>
    public required double? LocationEvidenceOffsetS { get; set; }

    public string? PlaceLabel { get; set; }

    public required string ContentType { get; set; }

    public required long SizeBytes { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public double? DurationSeconds { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UploadedAt { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public string? LastError { get; set; }

    /// <summary>On a Duplicate only: the asset that holds the bytes.</summary>
    public Guid? DuplicateOfId { get; set; }

    public CameraDto? Camera { get; set; }

    public GpsRejectionDto? GpsRejection { get; set; }

    public required TakenAtSource TakenAtSource { get; set; }

    public Guid? CapturedByContactId { get; set; }

    public CapturedBySource? CapturedBySource { get; set; }

    public string? SourceAlbum { get; set; }

    public DateTimeOffset? TrashedAt { get; set; }

    /// <summary>When the trash is purged of it (<c>TrashedAt</c> + retention); null unless trashed.</summary>
    public DateTimeOffset? PurgesAt { get; set; }

    /// <summary>Presigned GET, long expiry; null until processed.</summary>
    public string? ThumbUrl { get; set; }

    /// <summary>Presigned GET, short expiry; only on the single-asset endpoint.</summary>
    public string? OriginalUrl { get; set; }
}
