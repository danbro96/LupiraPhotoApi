using System.Net.Http.Json;
using Lupira.Testing.Postgres;
using LupiraPhotoApi.Core.Application.Processing;
using LupiraPhotoApi.Core.Domain;
using LupiraPhotoApi.Core.Dtos.Photos;
using Xunit;

namespace LupiraPhotoApi.IntegrationTests;

/// <summary>History re-geotagging: a dry run lists photos placed from location history; apply re-derives them.</summary>
public class HistoryGeotagTests(PhotoApiTestFactory factory) : IntegrationTest(factory)
{
    private static async Task<ReprocessHistoryGeotagsResponse> ReprocessAsync(HttpClient api, ReprocessHistoryGeotagsRequest request)
    {
        var response = await api.PostAsJsonAsync("/photos/history-geotags/reprocess", request, Json);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ReprocessHistoryGeotagsResponse>(Json))!;
    }

    [Fact]
    public async Task DryRun_ListsHistoryPlacedPhotos_ApplyRederivesThem()
    {
        Factory.History.Hit = new LocationHistoryHit { Latitude = 59.38, Longitude = 18.02, Label = "Home" };
        var api = Factory.ApiClient("anna@example.com");
        var noGps = TinyJpeg(0);
        var placed = await UploadFlowAsync(api, PhotoDeclare(noGps, mediaStoreId: "media-0", lat: null, lon: null), noGps);
        await WaitForStatusAsync(api, placed, AssetStatus.Ready);
        var withGps = TinyJpeg(1);
        var gpsDeclare = PhotoDeclare(withGps, mediaStoreId: "media-1");
        gpsDeclare.TakenAt = gpsDeclare.TakenAt.AddHours(1);
        var gps = await UploadFlowAsync(api, gpsDeclare, withGps);
        await WaitForStatusAsync(api, gps, AssetStatus.Ready);
        Factory.History.Hit = null;

        var dryRun = await ReprocessAsync(api, new ReprocessHistoryGeotagsRequest());
        var listed = Assert.Single(dryRun.Items);
        Assert.Equal((placed, "Home"), (listed.Id, listed.PlaceLabel));
        Assert.Equal(GeotagSource.LocationHistory, (await WaitForStatusAsync(api, placed, AssetStatus.Ready)).GeotagSource);

        Assert.Equal(1, (await ReprocessAsync(api, new ReprocessHistoryGeotagsRequest { Apply = true })).Count);
        var rederived = await WaitForStatusAsync(api, placed, AssetStatus.Ready);
        Assert.Equal(GeotagSource.None, rederived.GeotagSource);
        Assert.Null(rederived.Latitude);
        Assert.Equal(GeotagSource.ExifGps, (await WaitForStatusAsync(api, gps, AssetStatus.Ready)).GeotagSource);
    }

    [Fact]
    public async Task Reprocess_WithFromAfterTo_IsRejected()
    {
        var api = Factory.ApiClient("anna@example.com");
        var response = await api.PostAsJsonAsync(
            "/photos/history-geotags/reprocess",
            new ReprocessHistoryGeotagsRequest { From = DateTimeOffset.UtcNow, To = DateTimeOffset.UtcNow.AddDays(-1) },
            Json);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }
}
