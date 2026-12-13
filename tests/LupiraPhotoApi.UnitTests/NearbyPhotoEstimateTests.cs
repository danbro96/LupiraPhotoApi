using LupiraPhotoApi.Core.Domain;
using Xunit;

namespace LupiraPhotoApi.UnitTests;

public class NearbyPhotoEstimateTests
{
    private static readonly DateTimeOffset TakenAt = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    private static GpsNeighbor At(double hours, double lat, double lon) => new()
    {
        Id = Guid.NewGuid(),
        TakenAt = TakenAt.AddHours(hours),
        Latitude = lat,
        Longitude = lon,
        PlaceLabel = null,
    };

    [Fact]
    public void Bracketed_AndAgreeing_TakesTheNearer()
    {
        var before = At(-10, 59.437, 24.745);
        var after = At(3, 59.45, 24.75);

        Assert.Same(after, NearbyPhotoEstimate.Pick(TakenAt, before, after));
        Assert.InRange(NearbyPhotoEstimate.BracketSpreadM(TakenAt, before, after)!.Value, 1400, 1600);
    }

    [Fact]
    public void Bracketed_ButFarApart_TakesOnlyACloseSide()
    {
        var before = At(-1.5, 59.33, 18.07);
        var after = At(1, 57.70, 11.97);

        Assert.Same(after, NearbyPhotoEstimate.Pick(TakenAt, before, after));
        Assert.Null(NearbyPhotoEstimate.BracketSpreadM(TakenAt, before, after));
        Assert.Null(NearbyPhotoEstimate.Pick(TakenAt, At(-3, 59.33, 18.07), At(4, 57.70, 11.97)));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(-2, true)]
    [InlineData(3, false)]
    public void OneSide_CountsOnlyFromClose(double hours, bool used)
    {
        var neighbor = At(hours, 59.33, 18.07);
        var picked = hours < 0 ? NearbyPhotoEstimate.Pick(TakenAt, neighbor, null) : NearbyPhotoEstimate.Pick(TakenAt, null, neighbor);

        Assert.Equal(used, picked is not null);
    }

    [Fact]
    public void BothBeyondTheBracketWindow_GiveNothing()
    {
        var before = At(-13, 59.33, 18.07);
        var after = At(13, 59.33, 18.07);

        Assert.Null(NearbyPhotoEstimate.Pick(TakenAt, before, after));
        Assert.Null(NearbyPhotoEstimate.BracketSpreadM(TakenAt, before, after));
    }
}
