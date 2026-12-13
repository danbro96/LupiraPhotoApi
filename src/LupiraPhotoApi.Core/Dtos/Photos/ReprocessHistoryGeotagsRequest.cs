namespace LupiraPhotoApi.Core.Dtos.Photos;

/// <summary>Selects Ready photos placed from location history or nearby photos, optionally within a capture-time window.</summary>
public sealed class ReprocessHistoryGeotagsRequest
{
    public DateTimeOffset? From { get; set; }

    public DateTimeOffset? To { get; set; }

    /// <summary>Re-derive the matches; without it the request only lists them.</summary>
    public bool Apply { get; set; }
}
