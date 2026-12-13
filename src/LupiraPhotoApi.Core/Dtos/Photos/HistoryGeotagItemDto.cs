namespace LupiraPhotoApi.Core.Dtos.Photos;

/// <summary>A photo placed from location history or nearby photos, with the place it holds before re-deriving.</summary>
public sealed class HistoryGeotagItemDto
{
    public required Guid Id { get; set; }

    public required DateTimeOffset TakenAt { get; set; }

    public string? PlaceLabel { get; set; }
}
