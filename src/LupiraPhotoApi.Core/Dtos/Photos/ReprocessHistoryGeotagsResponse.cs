namespace LupiraPhotoApi.Core.Dtos.Photos;

public sealed class ReprocessHistoryGeotagsResponse
{
    public required int Count { get; set; }

    public required List<HistoryGeotagItemDto> Items { get; set; }
}
