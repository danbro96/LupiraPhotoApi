namespace LupiraPhotoApi.Core.Dtos.Photos;

/// <summary>A photo placed from location history, with the place it holds before reprocessing.</summary>
public sealed class HistoryGeotagItemDto
{
    public required Guid Id { get; set; }

    public required DateTimeOffset TakenAt { get; set; }

    public string? PlaceLabel { get; set; }
}
