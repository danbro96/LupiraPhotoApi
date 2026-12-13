using LupiraPhotoApi.Core.Domain;
using Xunit;

namespace LupiraPhotoApi.UnitTests;

public class LocationCertaintyRuleTests
{
    [Theory]
    [InlineData(GeotagSource.None, false, null, null, null)]
    [InlineData(GeotagSource.ExifGps, false, null, null, LocationCertainty.Exact)]
    [InlineData(GeotagSource.Manual, false, null, null, LocationCertainty.Exact)]
    [InlineData(GeotagSource.Manual, true, null, 500.0, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.Folder, false, null, null, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.LocationHistory, true, 1800.0, 250.0, LocationCertainty.Likely)]
    [InlineData(GeotagSource.LocationHistory, true, 1801.0, 100.0, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.LocationHistory, true, 60.0, 251.0, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.LocationHistory, true, null, 100.0, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.LocationHistory, true, 60.0, null, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.LocationHistory, false, null, null, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.NearbyPhotos, true, 1800.0, null, LocationCertainty.Likely)]
    [InlineData(GeotagSource.NearbyPhotos, true, 1800.0, 1000.0, LocationCertainty.Likely)]
    [InlineData(GeotagSource.NearbyPhotos, true, 600.0, 1001.0, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.NearbyPhotos, true, 1801.0, null, LocationCertainty.Approximate)]
    [InlineData(GeotagSource.NearbyPhotos, false, null, null, LocationCertainty.Approximate)]
    public void Of_FollowsSourceAndEvidence(GeotagSource source, bool hasEvidence, double? offsetS, double? uncertaintyM, LocationCertainty? expected)
    {
        var evidence = hasEvidence ? new LocationEvidence { OffsetS = offsetS, UncertaintyM = uncertaintyM } : null;

        Assert.Equal(expected, LocationCertaintyRule.Of(source, evidence));
    }
}
