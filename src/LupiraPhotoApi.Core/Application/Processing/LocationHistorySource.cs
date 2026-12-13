namespace LupiraPhotoApi.Core.Application.Processing;

public enum LocationHistorySource
{
    /// <summary>A stay spanning the time.</summary>
    Visit,

    /// <summary>The nearest single fix.</summary>
    Fix,
}
