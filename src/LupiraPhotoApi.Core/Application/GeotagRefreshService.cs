using Lupira.Identity.Marten;
using LupiraPhotoApi.Core.Application.Processing;
using LupiraPhotoApi.Core.Domain;
using Marten;
using Marten.Linq.MatchesSql;

namespace LupiraPhotoApi.Core.Application;

/// <summary>Re-derives, in place and without the original, the geotags that never rested on the file's own GPS: when the
/// evidence around a photo changes and when the geotag rules do. A file fix it skips was either rejected, and so skipped
/// anyway, or accepted, which would have made the geotag ExifGps.</summary>
public sealed class GeotagRefreshService(IDocumentSession session, GeotagResolver resolver)
{
    public async Task<int> RefreshAsync(IReadOnlyList<PhotoAsset> assets, CancellationToken ct)
    {
        var subs = new Dictionary<Guid, string?>();
        var refreshed = 0;
        foreach (var asset in assets.Where(IsRefreshable))
        {
            if (!subs.TryGetValue(asset.PrincipalId, out var sub))
                subs[asset.PrincipalId] = sub = (await session.LoadAsync<Principal>(asset.PrincipalId, ct))?.AuthentikSub;
            if (sub is null) continue;

            await resolver.ResolveAsync(asset, fileFix: null, sub, ct);
            session.Store(asset);
            refreshed++;
        }

        if (refreshed > 0) await session.SaveChangesAsync(ct);
        return refreshed;
    }

    /// <summary>The owner's phone photos without a position, or estimated from nearby photos, within
    /// <see cref="NearbyPhotoEstimate.BracketWindow"/> of any of <paramref name="takenAts"/> — after a GPS photo there
    /// arrived, left or changed.</summary>
    public async Task<int> RefreshAroundAsync(Guid principalId, IEnumerable<DateTimeOffset> takenAts, CancellationToken ct)
    {
        var assets = new Dictionary<Guid, PhotoAsset>();
        foreach (var (from, to) in Spans(takenAts))
        {
            var inSpan = await session.Query<PhotoAsset>()
                .Where(a => a.PrincipalId == principalId && a.Status == AssetStatus.Ready && a.TrashedAt == null
                         && !a.DeviceId.StartsWith(DeviceIds.ImportPrefix)
                         && (a.GeotagSource == GeotagSource.None || a.GeotagSource == GeotagSource.NearbyPhotos)
                         && a.TakenAt >= from && a.TakenAt <= to)
                .ToListAsync(ct);
            foreach (var asset in inSpan) assets.TryAdd(asset.Id, asset);
        }

        return await RefreshAsync([.. assets.Values], ct);
    }

    /// <summary>Phone photos whose geotag was derived under older rules, oldest capture first.</summary>
    public async Task<int> RefreshOutdatedAsync(int batch, CancellationToken ct)
    {
        var assets = await session.Query<PhotoAsset>()
            .Where(a => a.Status == AssetStatus.Ready && a.TrashedAt == null
                     && !a.DeviceId.StartsWith(DeviceIds.ImportPrefix)
                     && (a.GeotagSource == GeotagSource.None || a.GeotagSource == GeotagSource.LocationHistory
                         || a.GeotagSource == GeotagSource.NearbyPhotos)
                     // A document written before versioning has no key, and null never compares less.
                     && a.MatchesSql("coalesce((d.data ->> 'GeotagRulesVersion')::int, 0) < ?", GeotagResolver.RulesVersion))
            .OrderBy(a => a.TakenAt)
            .Take(batch)
            .ToListAsync(ct);
        return await RefreshAsync(assets, ct);
    }

    /// <summary>An ExifGps phone photo is evidence for the photos around it.</summary>
    public static bool IsNeighborEvidence(PhotoAsset asset) =>
        asset.GeotagSource == GeotagSource.ExifGps && DeviceIds.IsPhone(asset.DeviceId);

    internal static bool IsRefreshable(PhotoAsset asset) =>
        asset is { Status: AssetStatus.Ready, GeotagSource: GeotagSource.None or GeotagSource.LocationHistory or GeotagSource.NearbyPhotos };

    private static List<(DateTimeOffset From, DateTimeOffset To)> Spans(IEnumerable<DateTimeOffset> takenAts)
    {
        var spans = new List<(DateTimeOffset From, DateTimeOffset To)>();
        foreach (var takenAt in takenAts.Select(t => t.ToUniversalTime()).Order())
        {
            var (from, to) = (takenAt - NearbyPhotoEstimate.BracketWindow, takenAt + NearbyPhotoEstimate.BracketWindow);
            if (spans.Count > 0 && from <= spans[^1].To) spans[^1] = (spans[^1].From, to);
            else spans.Add((from, to));
        }

        return spans;
    }
}
