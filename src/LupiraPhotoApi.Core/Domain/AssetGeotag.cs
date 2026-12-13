namespace LupiraPhotoApi.Core.Domain;

/// <summary>Sets a position with its source and evidence, so the certainty always matches them.</summary>
public static class AssetGeotag
{
    public static void Set(PhotoAsset asset, double? latitude, double? longitude, GeotagSource source, LocationEvidence? evidence = null)
    {
        (asset.Latitude, asset.Longitude, asset.GeotagSource) = (latitude, longitude, source);
        asset.LocationEvidence = evidence;
        asset.LocationCertainty = LocationCertaintyRule.Of(source, evidence);
    }
}
