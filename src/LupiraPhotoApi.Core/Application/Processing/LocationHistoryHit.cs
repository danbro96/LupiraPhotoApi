namespace LupiraPhotoApi.Core.Application.Processing;

/// <summary>A place match from the owner's location history (~100 m quantized coordinates) with the evidence behind it.</summary>
public sealed class LocationHistoryHit
{
    public required double Latitude { get; set; }

    public required double Longitude { get; set; }

    public required LocationHistorySource Source { get; set; }

    /// <summary>When the fix nearest the time was taken: a fix match's own, or a visit's while its raw fixes are kept.</summary>
    public required DateTimeOffset? FixAt { get; set; }

    /// <summary>On a visit match: the stay's radius.</summary>
    public required double? RadiusM { get; set; }

    /// <summary>On a visit match: the longest stretch without data inside the stay.</summary>
    public required double? MaxGapS { get; set; }
}
