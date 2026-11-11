using Lupira.Results;
using LupiraPhotoApi.Core.Domain;
using LupiraPhotoApi.Core.Dtos.Photos;
using Marten;

namespace LupiraPhotoApi.Core.Application;

/// <summary>Re-derives the location of photos placed from location history (no fix of their own), e.g. after the location
/// data behind them was repaired. A photo whose time no longer has location evidence ends with no location.</summary>
public sealed class HistoryGeotagService(IDocumentSession session)
{
    public const int MaxAssets = 2000;

    public async Task<OpResult<ReprocessHistoryGeotagsResponse>> ReprocessAsync(Guid principalId, ReprocessHistoryGeotagsRequest req, CancellationToken ct)
    {
        if (req.From > req.To)
            return OpResult<ReprocessHistoryGeotagsResponse>.Invalid("from must not be after to.");

        var query = session.Query<PhotoAsset>()
            .Where(a => a.PrincipalId == principalId && a.Status == AssetStatus.Ready && a.TrashedAt == null
                     && a.GeotagSource == GeotagSource.LocationHistory);
        if (req.From?.ToUniversalTime() is { } from) query = query.Where(a => a.TakenAt >= from);
        if (req.To?.ToUniversalTime() is { } to) query = query.Where(a => a.TakenAt <= to);
        var assets = await query.OrderBy(a => a.TakenAt).Take(MaxAssets + 1).ToListAsync(ct);
        if (assets.Count > MaxAssets)
            return OpResult<ReprocessHistoryGeotagsResponse>.Invalid($"More than {MaxAssets} assets match — narrow the window.");

        var items = assets.Select(a => new HistoryGeotagItemDto { Id = a.Id, TakenAt = a.TakenAt, PlaceLabel = a.PlaceLabel }).ToList();
        if (req.Apply)
        {
            foreach (var asset in assets.Where(AssetLifecycle.TryReprocess)) session.Store(asset);
            await session.SaveChangesAsync(ct);
        }

        return OpResult<ReprocessHistoryGeotagsResponse>.Ok(new ReprocessHistoryGeotagsResponse { Count = items.Count, Items = items });
    }
}
