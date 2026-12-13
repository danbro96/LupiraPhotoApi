using System.Net.Http.Json;
using Lupira.Testing.Postgres;
using LupiraPhotoApi.Core.Application;
using LupiraPhotoApi.Core.Application.Processing;
using LupiraPhotoApi.Core.Domain;
using LupiraPhotoApi.Core.Dtos.Photos;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LupiraPhotoApi.IntegrationTests;

/// <summary>Photos without a fix of their own placed from the owner's phone GPS photos around them, kept current as those
/// photos arrive and leave, and re-derived when the geotag rules change.</summary>
public class NearbyGeotagTests(PhotoApiTestFactory factory) : IntegrationTest(factory)
{
    private static readonly DateTimeOffset T = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    private static async Task<Guid> ShotAsync(HttpClient api, int variant, DateTimeOffset takenAt, double? lat, double? lon)
    {
        var bytes = TinyJpeg(variant);
        var declare = PhotoDeclare(bytes, mediaStoreId: $"media-{variant}", lat: lat, lon: lon);
        declare.TakenAt = takenAt;
        var id = await UploadFlowAsync(api, declare, bytes);
        await WaitForStatusAsync(api, id, AssetStatus.Ready);
        return id;
    }

    private static Task<PhotoAssetDto?> GetAsync(HttpClient api, Guid id) => api.GetFromJsonAsync<PhotoAssetDto>($"/photos/{id}", Json);

    [Fact]
    public async Task AScreenshotBetweenTwoGpsPhoneShots_IsEstimatedFromTheNearer()
    {
        Factory.Geo.Label = "Tallinn";
        var api = Factory.ApiClient("anna@example.com");
        await ShotAsync(api, 0, T.AddHours(-1), 59.437, 24.745);
        await ShotAsync(api, 1, T.AddHours(2), 59.44, 24.76);

        var screenshot = (await GetAsync(api, await ShotAsync(api, 2, T, null, null)))!;

        Assert.Equal((GeotagSource.NearbyPhotos, 59.437, "Tallinn"), (screenshot.GeotagSource, screenshot.Latitude!.Value, screenshot.PlaceLabel));
        Assert.Equal((LocationCertainty.Approximate, 3600.0), (screenshot.LocationCertainty!.Value, screenshot.LocationEvidenceOffsetS!.Value));
        Assert.InRange(screenshot.LocationUncertaintyM!.Value, 900, 1100);
    }

    [Fact]
    public async Task AGpsShotUploadedLater_RederivesTheScreenshot()
    {
        var api = Factory.ApiClient("anna@example.com");
        var screenshot = await ShotAsync(api, 0, T, null, null);
        Assert.Equal(GeotagSource.None, (await GetAsync(api, screenshot))!.GeotagSource);

        await ShotAsync(api, 1, T.AddMinutes(30), 59.437, 24.745);

        var estimated = await WaitForGeotagAsync(api, screenshot, GeotagSource.NearbyPhotos);
        Assert.Equal((59.437, LocationCertainty.Likely), (estimated.Latitude!.Value, estimated.LocationCertainty!.Value));
    }

    [Fact]
    public async Task AnImportedCamerasFix_IsIgnored()
    {
        var api = Factory.ApiClient("anna@example.com");
        await StoreAsync(Located(await PrincipalIdAsync(api), 59.437, 24.745, T.AddMinutes(-10)));

        var screenshot = await ShotAsync(api, 0, T, null, null);

        Assert.Equal(GeotagSource.None, (await GetAsync(api, screenshot))!.GeotagSource);
    }

    [Fact]
    public async Task TrashingTheNeighbour_RederivesTheScreenshot_AndRestoringBringsItBack()
    {
        var api = Factory.ApiClient("anna@example.com");
        var gps = await ShotAsync(api, 0, T.AddMinutes(-30), 59.437, 24.745);
        var screenshot = await ShotAsync(api, 1, T, null, null);
        Assert.Equal(GeotagSource.NearbyPhotos, (await GetAsync(api, screenshot))!.GeotagSource);

        (await api.PostAsync($"/photos/{gps}/trash", null)).EnsureSuccessStatusCode();
        var cleared = (await GetAsync(api, screenshot))!;
        Assert.Equal((GeotagSource.None, null, null), (cleared.GeotagSource, cleared.Latitude, cleared.LocationCertainty));

        (await api.PostAsync($"/photos/{gps}/restore", null)).EnsureSuccessStatusCode();
        Assert.Equal(GeotagSource.NearbyPhotos, (await GetAsync(api, screenshot))!.GeotagSource);
    }

    [Fact]
    public async Task DeletingTheOnlyNeighbour_LeavesTheScreenshotWithoutAPosition()
    {
        var api = Factory.ApiClient("anna@example.com");
        var gps = await ShotAsync(api, 0, T.AddMinutes(-30), 59.437, 24.745);
        var screenshot = await ShotAsync(api, 1, T, null, null);
        Assert.Equal(GeotagSource.NearbyPhotos, (await GetAsync(api, screenshot))!.GeotagSource);

        (await api.DeleteAsync($"/photos/{gps}")).EnsureSuccessStatusCode();

        Assert.Equal(GeotagSource.None, (await GetAsync(api, screenshot))!.GeotagSource);
    }

    [Fact]
    public async Task RetimingTheNeighbourFiveHoursAway_RederivesTheScreenshotsAtBothTimes()
    {
        var api = Factory.ApiClient("anna@example.com");
        var gps = await ShotAsync(api, 0, T.AddMinutes(-30), 59.437, 24.745);
        var atOldTime = await ShotAsync(api, 1, T, null, null);
        var atNewTime = await ShotAsync(api, 2, T.AddHours(-5), null, null);
        Assert.Equal(GeotagSource.NearbyPhotos, (await GetAsync(api, atOldTime))!.GeotagSource);
        Assert.Equal(GeotagSource.None, (await GetAsync(api, atNewTime))!.GeotagSource);

        var retime = await api.PostAsJsonAsync("/photos/retime", new RetimePhotosRequest { Ids = [gps], ShiftBy = TimeSpan.FromHours(-5) }, Json);
        retime.EnsureSuccessStatusCode();

        Assert.Equal(GeotagSource.None, (await GetAsync(api, atOldTime))!.GeotagSource);
        var estimated = (await GetAsync(api, atNewTime))!;
        Assert.Equal((GeotagSource.NearbyPhotos, 1800.0), (estimated.GeotagSource, estimated.LocationEvidenceOffsetS!.Value));
    }

    [Fact]
    public async Task AGeotagFromOlderRules_IsRederivedByOneJanitorPass_AndStamped()
    {
        var api = Factory.ApiClient("anna@example.com");
        var me = await PrincipalIdAsync(api);
        var gps = Located(me, 59.437, 24.745, T.AddMinutes(-10));
        var stale = Seeded(me);
        stale.TakenAt = T;
        foreach (var phone in new[] { gps, stale }) phone.DeviceId = "device-1";
        await using (var session = Factory.Store.LightweightSession())
        {
            session.Store(gps, stale);
            session.QueueSqlCommand("update photo.mt_doc_photoasset set data = data - 'GeotagRulesVersion' where id = ?", stale.Id);
            await session.SaveChangesAsync();
        }

        using (var scope = Factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<GeotagRefreshService>().RefreshOutdatedAsync(500, CancellationToken.None);

        await using var query = Factory.Store.QuerySession();
        var refreshed = (await query.LoadAsync<PhotoAsset>(stale.Id))!;
        Assert.Equal((GeotagSource.NearbyPhotos, GeotagResolver.RulesVersion), (refreshed.GeotagSource, refreshed.GeotagRulesVersion));
        using var again = Factory.Services.CreateScope();
        Assert.Equal(0, await again.ServiceProvider.GetRequiredService<GeotagRefreshService>().RefreshOutdatedAsync(500, CancellationToken.None));
    }
}
