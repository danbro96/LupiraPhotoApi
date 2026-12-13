namespace LupiraPhotoApi.Core.Domain;

/// <summary>What a derived position rests on. Absent for a fix taken with the photo.</summary>
public sealed class LocationEvidence
{
    /// <summary>The radius the true spot likely lies within.</summary>
    public required double? UncertaintyM { get; set; }

    /// <summary>The time between the capture and the evidence.</summary>
    public required double? OffsetS { get; set; }
}
