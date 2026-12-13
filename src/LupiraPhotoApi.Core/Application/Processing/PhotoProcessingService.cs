using System.Security.Cryptography;
using LupiraPhotoApi.Core.Domain;
using LupiraPhotoApi.Core.Storage;

namespace LupiraPhotoApi.Core.Application.Processing;

/// <summary>The per-asset pipeline: original → thumbnail → geotag. Mutates the asset in place; the
/// worker owns claiming, persistence, and retry bookkeeping. Thumbnail failure throws (retryable);
/// geotag lookups are soft — an asset becomes Ready without a label rather than being held hostage
/// to Geo/Location availability.</summary>
public sealed class PhotoProcessingService(
    IObjectStore store,
    IPhotoThumbnailer photoThumbnailer,
    IVideoThumbnailer videoThumbnailer,
    GeotagResolver geotagResolver,
    IMediaMetadataReader metadataReader)
{
    public async Task ProcessAsync(PhotoAsset asset, string authentikSub, CancellationToken ct)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"lupira-photo-{asset.Id:N}");
        try
        {
            // Hash rides the copy the thumbnail already needs — no client-side hashing of huge videos.
            using (var sha = SHA256.Create())
            {
                await using var target = File.Create(tempPath);
                await using var hashing = new CryptoStream(target, sha, CryptoStreamMode.Write, leaveOpen: true);
                await using (var source = await store.GetStreamAsync(asset.OriginalKey, ct))
                    await source.CopyToAsync(hashing, ct);
                await hashing.FlushFinalBlockAsync(ct);
                asset.Sha256 = Convert.ToHexStringLower(sha.Hash!);
            }

            var thumb = asset.Kind == AssetKind.Photo
                ? await photoThumbnailer.CreateAsync(tempPath, ct)
                : await videoThumbnailer.CreateAsync(tempPath, ct);

            var thumbKey = ObjectKeys.Thumb(asset.PrincipalId, asset.TakenAt, asset.Id);
            using (var thumbStream = new MemoryStream(thumb.WebpBytes))
                await store.PutAsync(thumbKey, thumbStream, thumb.WebpBytes.Length, "image/webp", ct);
            // The key follows TakenAt, so a retimed asset's old thumbnail would otherwise be orphaned.
            if (asset.ThumbKey is { } oldThumbKey && oldThumbKey != thumbKey) await store.DeleteAsync(oldThumbKey, ct);
            asset.ThumbKey = thumbKey;
            asset.Width ??= thumb.SourceWidth;
            asset.Height ??= thumb.SourceHeight;

            var metadata = await metadataReader.ReadAsync(tempPath, asset.Kind, ct);
            if (metadata.Camera is { } camera) asset.Camera = camera;
            var fileFix = metadata is { Latitude: { } lat, Longitude: { } lon } ? (lat, lon) : ((double, double)?)null;
            await geotagResolver.ResolveAsync(asset, fileFix, authentikSub, ct);
        }
        finally
        {
            try
            {
                File.Delete(tempPath);
            }
            catch (IOException)
            {
            }
        }
    }
}
