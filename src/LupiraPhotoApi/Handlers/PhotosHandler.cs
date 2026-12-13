using Lupira.Hosting.Problems;
using Lupira.Identity.Marten.AspNetCore;
using LupiraPhotoApi.Core.Application;
using LupiraPhotoApi.Core.Domain;
using LupiraPhotoApi.Core.Dtos.Photos;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LupiraPhotoApi.Handlers;

public sealed class PhotosHandler(
    CurrentUser user,
    PhotoDeclareService declareService,
    PhotoCompleteService completeService,
    PhotoQueryService queryService,
    PhotoStatsService statsService,
    PhotoDeleteService deleteService,
    PhotoTrashService trashService,
    PhotoCurationService curationService,
    GpsSweepService gpsSweepService,
    HistoryGeotagService historyGeotagService,
    PhotoAlbumService albumService)
{
    public async Task<Results<Ok<DeclaredPhotoResponse>, ProblemHttpResult, UnauthorizedHttpResult>> DeclareAsync(
        DeclarePhotoRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await declareService.DeclareAsync(u.Id, request, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> CompleteAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await completeService.CompleteAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> ReprocessAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await completeService.ReprocessAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<PhotoListResponse>, ProblemHttpResult, UnauthorizedHttpResult>> ListAsync(
        DateTimeOffset? from, DateTimeOffset? to, string? bbox, AssetKind? kind, AssetStatus? status, bool? located,
        LocationCertainty? certainty, string? place, string? sourceAlbum, bool? trashed, PhotoSort? sort, int? limit, string? cursor, CancellationToken ct)
    {
        Bbox? parsed = null;
        if (bbox is not null)
        {
            if (!Bbox.TryParse(bbox, out var b))
                return Problems.BadRequest("bbox must be minLon,minLat,maxLon,maxLat.");
            parsed = b;
        }

        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(
            await queryService.ListAsync(u.Id, from, to, parsed, kind, status, located, certainty, place, sourceAlbum, trashed, sort, limit, cursor, ct));
    }

    public async Task<Results<Ok<PhotoListResponse>, ProblemHttpResult, UnauthorizedHttpResult>> LookupAsync(
        LookupPhotosRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await queryService.LookupAsync(u.Id, request.Ids, ct));
    }

    public async Task<Results<Ok<PhotoStats>, ProblemHttpResult, UnauthorizedHttpResult>> StatsAsync(CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return TypedResults.Ok(await statsService.GetAsync(u.Id, ct));
    }

    public async Task<Results<Ok<List<PhotoPlaceCount>>, UnauthorizedHttpResult>> PlacesAsync(
        string? q, int? limit, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return TypedResults.Ok(await statsService.PlacesAsync(u.Id, q, limit, ct));
    }

    public async Task<Results<Ok<List<PhotoDensityCellDto>>, ProblemHttpResult, UnauthorizedHttpResult>> DensityAsync(
        DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await statsService.DensityAsync(u.Id, from, to, ct));
    }

    public async Task<Results<Ok<PhotoMapResponse>, ProblemHttpResult, UnauthorizedHttpResult>> MapAsync(
        string bbox, double? zoom, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        if (!Bbox.TryParse(bbox, out var parsed))
            return Problems.BadRequest("bbox must be minLon,minLat,maxLon,maxLat.");
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await queryService.MapAsync(u.Id, parsed, zoom, from, to, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> GetAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await queryService.GetAsync(u.Id, id, ct));
    }

    public async Task<Results<NoContent, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> DeleteAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.NoContentNotFoundProblem(await deleteService.DeleteAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> TrashAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await trashService.TrashAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> RestoreAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await trashService.RestoreAsync(u.Id, id, ct));
    }

    public async Task<Results<NoContent, UnauthorizedHttpResult>> EmptyTrashAsync(CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        await deleteService.EmptyTrashAsync(u.Id, ct);
        return TypedResults.NoContent();
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> UpdateAsync(
        Guid id, UpdatePhotoRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await curationService.UpdateAsync(u.Id, id, request, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> SetLocationAsync(
        Guid id, SetPhotoLocationRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await curationService.SetLocationAsync(u.Id, id, request, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> ClearLocationAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await curationService.ClearLocationAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<RelocatePhotosResponse>, ProblemHttpResult, UnauthorizedHttpResult>> RelocateAsync(
        RelocatePhotosRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await curationService.RelocateAsync(u.Id, request, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> SetTakenAtAsync(
        Guid id, SetPhotoTakenAtRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await curationService.SetTakenAtAsync(u.Id, id, request, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> ClearTakenAtAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await curationService.ClearTakenAtAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<RetimePhotosResponse>, ProblemHttpResult, UnauthorizedHttpResult>> RetimeAsync(
        RetimePhotosRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await curationService.RetimeAsync(u.Id, request, ct));
    }

    public async Task<Results<Ok<GpsSweepResponse>, ProblemHttpResult, UnauthorizedHttpResult>> GpsSweepAsync(
        GpsSweepRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await gpsSweepService.SweepAsync(u.Id, request, ct));
    }

    public async Task<Results<Ok<ReprocessHistoryGeotagsResponse>, ProblemHttpResult, UnauthorizedHttpResult>> ReprocessHistoryGeotagsAsync(
        ReprocessHistoryGeotagsRequest request, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkProblem(await historyGeotagService.ReprocessAsync(u.Id, request, ct));
    }

    public async Task<Results<Ok<PhotoAssetDto>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> RestoreGpsAsync(
        Guid id, CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return OpResultMap.OkNotFoundProblem(await gpsSweepService.RestoreAsync(u.Id, id, ct));
    }

    public async Task<Results<Ok<List<PhotoAlbumDto>>, UnauthorizedHttpResult>> AlbumsAsync(CancellationToken ct)
    {
        var u = await user.GetAsync(ct);
        return TypedResults.Ok(await albumService.ListAsync(u.Id, ct));
    }
}
