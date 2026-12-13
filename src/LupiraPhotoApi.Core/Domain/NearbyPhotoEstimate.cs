namespace LupiraPhotoApi.Core.Domain;

/// <summary>Places a photo without a fix of its own at a GPS photo taken close by in time. Two neighbours that bracket it
/// and agree trust the nearer one from hours away; a lone neighbour, or two that disagree, only from close by.</summary>
public static class NearbyPhotoEstimate
{
    public const double MaxSpreadM = 25_000;

    public static readonly TimeSpan BracketWindow = TimeSpan.FromHours(12);
    public static readonly TimeSpan OneSidedWindow = TimeSpan.FromHours(2);

    public static GpsNeighbor? Pick(DateTimeOffset takenAt, GpsNeighbor? before, GpsNeighbor? after)
    {
        if (BracketSpreadM(takenAt, before, after) is not null)
            return Gap(takenAt, before!) <= Gap(takenAt, after!) ? before : after;
        return new[] { before, after }
            .OfType<GpsNeighbor>()
            .Where(n => Gap(takenAt, n) <= OneSidedWindow)
            .MinBy(n => Gap(takenAt, n));
    }

    /// <summary>The distance between the neighbours when they bracket <paramref name="takenAt"/> and agree; else null.</summary>
    public static double? BracketSpreadM(DateTimeOffset takenAt, GpsNeighbor? before, GpsNeighbor? after)
    {
        if (before is null || after is null || Gap(takenAt, before) > BracketWindow || Gap(takenAt, after) > BracketWindow) return null;
        var spread = GeoMath.DistanceMeters(before.Latitude, before.Longitude, after.Latitude, after.Longitude);
        return spread <= MaxSpreadM ? spread : null;
    }

    private static TimeSpan Gap(DateTimeOffset takenAt, GpsNeighbor neighbor) => (neighbor.TakenAt - takenAt).Duration();
}
