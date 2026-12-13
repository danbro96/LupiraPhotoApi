using LupiraPhotoApi.Core.Domain;
using Marten;

namespace LupiraPhotoApi.Core.Application.Processing;

/// <summary>Phone uploads only, on both sides: an imported camera's clock and whereabouts are not the phone's track.
/// Only fixes the photos took themselves count, so an estimate never rests on another estimate.</summary>
public sealed class NearbyPhotoLocator(IQuerySession session) : INearbyPhotoLocator
{
    public async Task<(GpsNeighbor? Before, GpsNeighbor? After)> FindAsync(PhotoAsset asset, CancellationToken ct)
    {
        if (!DeviceIds.IsPhone(asset.DeviceId)) return (null, null);

        var takenAt = asset.TakenAt.ToUniversalTime();
        var (from, to) = (takenAt - NearbyPhotoEstimate.BracketWindow, takenAt + NearbyPhotoEstimate.BracketWindow);
        var fixes = session.Query<PhotoAsset>()
            .Where(a => a.PrincipalId == asset.PrincipalId && a.Id != asset.Id && a.Status == AssetStatus.Ready && a.TrashedAt == null
                     && a.GeotagSource == GeotagSource.ExifGps && a.GpsRejection == null && a.Latitude != null && a.Longitude != null
                     && !a.DeviceId.StartsWith(DeviceIds.ImportPrefix));
        var before = await fixes.Where(a => a.TakenAt >= from && a.TakenAt < takenAt).OrderByDescending(a => a.TakenAt).FirstOrDefaultAsync(ct);
        var after = await fixes.Where(a => a.TakenAt > takenAt && a.TakenAt <= to).OrderBy(a => a.TakenAt).FirstOrDefaultAsync(ct);
        return (Neighbor(before), Neighbor(after));
    }

    private static GpsNeighbor? Neighbor(PhotoAsset? asset) => asset is null
        ? null
        : new GpsNeighbor
        {
            Id = asset.Id,
            TakenAt = asset.TakenAt,
            Latitude = asset.Latitude!.Value,
            Longitude = asset.Longitude!.Value,
            PlaceLabel = asset.PlaceLabel,
        };
}
