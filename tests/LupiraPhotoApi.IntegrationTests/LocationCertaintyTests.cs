using System.Net.Http.Json;
using Lupira.Testing.Postgres;
using LupiraPhotoApi.Core.Domain;
using LupiraPhotoApi.Core.Dtos.Photos;
using Xunit;

namespace LupiraPhotoApi.IntegrationTests;

/// <summary>How well each position is known: from the evidence behind a history match, and as a list filter.</summary>
public class LocationCertaintyTests(PhotoApiTestFactory factory) : IntegrationTest(factory)
{
    private static async Task<PhotoAssetDto> NoGpsShotAsync(HttpClient api)
    {
        var bytes = TinyJpeg();
        var id = await UploadFlowAsync(api, PhotoDeclare(bytes, lat: null, lon: null), bytes);
        return await WaitForStatusAsync(api, id, AssetStatus.Ready);
    }

    [Fact]
    public async Task HistoryVisit_WithATwoHourGap_IsApproximate()
    {
        Factory.History.Hit = HistoryVisit(59.38, 18.02, radiusM: 60, maxGapS: 7200);
        var api = Factory.ApiClient("anna@example.com");

        var ready = await NoGpsShotAsync(api);

        Assert.Equal((GeotagSource.LocationHistory, LocationCertainty.Approximate), (ready.GeotagSource, ready.LocationCertainty!.Value));
        Assert.Equal((100.0, 7200.0), (ready.LocationUncertaintyM!.Value, ready.LocationEvidenceOffsetS!.Value));
    }

    [Fact]
    public async Task HistoryFix_FiveMinutesAway_IsLikely()
    {
        Factory.History.HitAt = ts => HistoryFix(59.38, 18.02, ts.AddMinutes(-5));
        var api = Factory.ApiClient("anna@example.com");

        var ready = await NoGpsShotAsync(api);

        Assert.Equal((GeotagSource.LocationHistory, LocationCertainty.Likely), (ready.GeotagSource, ready.LocationCertainty!.Value));
        Assert.Equal(300, ready.LocationEvidenceOffsetS);
    }

    [Fact]
    public async Task CertaintyFilter_ListsOnlyThatCertainty()
    {
        var api = Factory.ApiClient("anna@example.com");
        var me = await PrincipalIdAsync(api);
        var day = new DateTimeOffset(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);
        var exact = Located(me, 59.437, 24.745, day);
        var likely = Located(me, 59.437, 24.745, day.AddHours(1), GeotagSource.LocationHistory, new LocationEvidence { UncertaintyM = 100, OffsetS = 60 });
        var approximate = Located(me, 59.437, 24.745, day.AddHours(2), GeotagSource.NearbyPhotos, new LocationEvidence { UncertaintyM = 6000, OffsetS = 10800 });
        var folder = Located(me, 57.70, 11.97, day.AddHours(3), GeotagSource.Folder);
        await StoreAsync(exact, likely, approximate, folder, Seeded(me));

        var listed = (await api.GetFromJsonAsync<PhotoListResponse>("/photos?certainty=Approximate", Json))!.Items;

        Assert.Equal([folder.Id, approximate.Id], listed.Select(i => i.Id));
        Assert.All(listed, i => Assert.Equal(LocationCertainty.Approximate, i.LocationCertainty));
        Assert.Equal([likely.Id], (await api.GetFromJsonAsync<PhotoListResponse>("/photos?certainty=Likely", Json))!.Items.Select(i => i.Id));
        var stats = (await api.GetFromJsonAsync<Core.Application.PhotoStats>("/photos/stats", Json))!;
        Assert.Equal(new Dictionary<string, int> { ["Exact"] = 1, ["Likely"] = 1, ["Approximate"] = 2 }, stats.ByLocationCertainty);
    }
}
