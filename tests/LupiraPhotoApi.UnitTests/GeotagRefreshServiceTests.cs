using LupiraPhotoApi.Core.Application;
using LupiraPhotoApi.Core.Domain;
using Xunit;

namespace LupiraPhotoApi.UnitTests;

public class GeotagRefreshServiceTests
{
    private static PhotoAsset Asset(GeotagSource source, string deviceId = "device-1", AssetStatus status = AssetStatus.Ready) => new()
    {
        Id = Guid.NewGuid(),
        PrincipalId = Guid.NewGuid(),
        DeviceId = deviceId,
        Status = status,
        GeotagSource = source,
    };

    [Theory]
    [InlineData(GeotagSource.None, true)]
    [InlineData(GeotagSource.LocationHistory, true)]
    [InlineData(GeotagSource.NearbyPhotos, true)]
    [InlineData(GeotagSource.ExifGps, false)]
    [InlineData(GeotagSource.Folder, false)]
    [InlineData(GeotagSource.Manual, false)]
    public void Refresh_SkipsPositionsThatRestOnTheFileOrAHand(GeotagSource source, bool refreshable) =>
        Assert.Equal(refreshable, GeotagRefreshService.IsRefreshable(Asset(source)));

    [Theory]
    [InlineData(AssetStatus.Uploaded)]
    [InlineData(AssetStatus.Duplicate)]
    [InlineData(AssetStatus.Failed)]
    public void Refresh_LeavesAssetsThatAreNotReady(AssetStatus status) =>
        Assert.False(GeotagRefreshService.IsRefreshable(Asset(GeotagSource.NearbyPhotos, status: status)));

    [Theory]
    [InlineData(GeotagSource.ExifGps, "device-1", true)]
    [InlineData(GeotagSource.ExifGps, "import:handelser", false)]
    [InlineData(GeotagSource.NearbyPhotos, "device-1", false)]
    public void OnlyAPhonesOwnFix_IsNeighborEvidence(GeotagSource source, string deviceId, bool evidence) =>
        Assert.Equal(evidence, GeotagRefreshService.IsNeighborEvidence(Asset(source, deviceId)));
}
