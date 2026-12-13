using LupiraPhotoApi.Core.Domain;

namespace LupiraPhotoApi.Core.Application.Processing;

/// <summary>The owner's nearest phone photos with their own GPS fix on either side of an asset's capture time,
/// within <see cref="NearbyPhotoEstimate.BracketWindow"/>.</summary>
public interface INearbyPhotoLocator
{
    Task<(GpsNeighbor? Before, GpsNeighbor? After)> FindAsync(PhotoAsset asset, CancellationToken ct);
}
