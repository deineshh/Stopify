using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries.Get;

public sealed record GetImportPreviewQuery(
    Guid PreviewId)
    : IQuery<ImportPreviewDetails>;
