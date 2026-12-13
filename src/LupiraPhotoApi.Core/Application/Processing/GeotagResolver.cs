using LupiraPhotoApi.Core.Domain;
using Microsoft.Extensions.Logging;

namespace LupiraPhotoApi.Core.Application.Processing;

/// <summary>A hand-set location → file EXIF GPS → the declared hint (phone coordinates or an import folder) → the owner's
/// location history → the owner's phone GPS photos around the capture time → none. A curated label beats reverse
/// geocoding; an estimate takes its neighbour's label. A rejected fix is skipped wherever it turns up.</summary>
public sealed class GeotagResolver(
    IReverseGeocoder reverseGeocoder,
    ILocationHistoryClient locationHistory,
    INearbyPhotoLocator nearbyPhotos,
    ILogger<GeotagResolver> logger)
{
    /// <summary>Bump when the chain or the location service's place-at answer changes: the janitor re-derives every
    /// geotag made under an older version.</summary>
    public const int RulesVersion = 1;

    /// <summary>Location history coordinates are quantized to ~100 m.</summary>
    private const double HistoryResolutionM = 100;

    public async Task ResolveAsync(PhotoAsset asset, (double Latitude, double Longitude)? fileFix, string authentikSub, CancellationToken ct)
    {
        asset.GeotagRulesVersion = RulesVersion;
        if (asset.LocationOverride is { } manual)
        {
            AssetGeotag.Set(asset, manual.Latitude, manual.Longitude, GeotagSource.Manual, ManualLocation.Evidence(manual));
            asset.PlaceLabel = manual.Label ?? await reverseGeocoder.ReverseLabelAsync(manual.Latitude, manual.Longitude, ct);
            return;
        }

        var hint = asset.PlaceHint ?? PlaceHint.LegacyDevice(asset);
        string? label = null;

        if (fileFix is { } file && !GpsSweepService.IsRejected(asset, file.Latitude, file.Longitude))
        {
            AssetGeotag.Set(asset, file.Latitude, file.Longitude, GeotagSource.ExifGps);
        }
        else if (hint is { Latitude: { } hintLat, Longitude: { } hintLon } && GeoMath.IsUsableFix(hintLat, hintLon)
                 && (hint.Source == PlaceHintSource.Folder || !GpsSweepService.IsRejected(asset, hintLat, hintLon)))
        {
            AssetGeotag.Set(asset, hintLat, hintLon, hint.Source == PlaceHintSource.Folder ? GeotagSource.Folder : GeotagSource.ExifGps);
        }
        else if (await locationHistory.PlaceAtAsync(authentikSub, asset.TakenAt, ct) is { } hit)
        {
            AssetGeotag.Set(asset, hit.Latitude, hit.Longitude, GeotagSource.LocationHistory, HistoryEvidence(asset, hit));
            logger.LogDebug("Asset {AssetId} geotagged from location history.", asset.Id);
        }
        else if (await EstimateAsync(asset, ct) is { } estimate)
        {
            AssetGeotag.Set(asset, estimate.Neighbor.Latitude, estimate.Neighbor.Longitude, GeotagSource.NearbyPhotos, estimate.Evidence);
            label = estimate.Neighbor.PlaceLabel;
        }
        else
        {
            AssetGeotag.Set(asset, null, null, GeotagSource.None);
        }

        if (hint?.Label is { } curated)
            label = curated;
        else if (asset.GeotagSource is GeotagSource.ExifGps or GeotagSource.Folder or GeotagSource.LocationHistory)
            label = await reverseGeocoder.ReverseLabelAsync(asset.Latitude!.Value, asset.Longitude!.Value, ct);
        asset.PlaceLabel = label;
    }

    /// <summary>A visit is as wide as its stay and as far off as its nearest fix, else its longest data gap; a fix is as far off as its time.</summary>
    private static LocationEvidence HistoryEvidence(PhotoAsset asset, LocationHistoryHit hit)
    {
        var fixOffset = hit.FixAt is { } fixAt ? Offset(fixAt, asset.TakenAt) : (double?)null;
        return hit.Source == LocationHistorySource.Visit
            ? new LocationEvidence { UncertaintyM = hit.RadiusM is { } radius ? Math.Max(radius, HistoryResolutionM) : null, OffsetS = fixOffset ?? hit.MaxGapS }
            : new LocationEvidence { UncertaintyM = HistoryResolutionM, OffsetS = fixOffset };
    }

    private async Task<(GpsNeighbor Neighbor, LocationEvidence Evidence)?> EstimateAsync(PhotoAsset asset, CancellationToken ct)
    {
        var (before, after) = await nearbyPhotos.FindAsync(asset, ct);
        if (NearbyPhotoEstimate.Pick(asset.TakenAt, before, after) is not { } neighbor) return null;
        return (neighbor, new LocationEvidence
        {
            UncertaintyM = NearbyPhotoEstimate.BracketSpreadM(asset.TakenAt, before, after),
            OffsetS = Offset(neighbor.TakenAt, asset.TakenAt),
        });
    }

    private static double Offset(DateTimeOffset a, DateTimeOffset b) => (a - b).Duration().TotalSeconds;
}
