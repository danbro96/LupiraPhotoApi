namespace LupiraPhotoApi.Core.Domain;

/// <summary>How well a position is known, from its source and the evidence behind it. Null only without a position.</summary>
public static class LocationCertaintyRule
{
    public const double LikelyHistoryUncertaintyM = 250;
    public const double LikelySpreadM = 1000;

    public static readonly TimeSpan LikelyOffset = TimeSpan.FromMinutes(30);

    public static LocationCertainty? Of(GeotagSource source, LocationEvidence? evidence) => source switch
    {
        GeotagSource.None => null,
        GeotagSource.ExifGps => LocationCertainty.Exact,
        GeotagSource.Manual when evidence?.UncertaintyM is null => LocationCertainty.Exact,
        GeotagSource.LocationHistory when IsClose(evidence) && evidence!.UncertaintyM <= LikelyHistoryUncertaintyM => LocationCertainty.Likely,
        GeotagSource.NearbyPhotos when IsClose(evidence) && evidence!.UncertaintyM is null or <= LikelySpreadM => LocationCertainty.Likely,
        _ => LocationCertainty.Approximate,
    };

    private static bool IsClose(LocationEvidence? evidence) => evidence?.OffsetS <= LikelyOffset.TotalSeconds;
}
