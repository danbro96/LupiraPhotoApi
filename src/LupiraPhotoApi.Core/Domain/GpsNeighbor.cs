namespace LupiraPhotoApi.Core.Domain;

/// <summary>A phone photo with its own GPS fix, taken near another photo's capture time.</summary>
public sealed class GpsNeighbor
{
    public required Guid Id { get; set; }

    public required DateTimeOffset TakenAt { get; set; }

    public required double Latitude { get; set; }

    public required double Longitude { get; set; }

    public required string? PlaceLabel { get; set; }
}
