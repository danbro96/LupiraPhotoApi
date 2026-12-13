namespace LupiraPhotoApi.Core.Domain;

public enum LocationCertainty
{
    /// <summary>The photo's own GPS fix, or a spot set by hand.</summary>
    Exact,

    /// <summary>Close evidence: within half an hour, from a tight stay or agreeing neighbours.</summary>
    Likely,

    /// <summary>An assumed place or distant evidence.</summary>
    Approximate,
}
