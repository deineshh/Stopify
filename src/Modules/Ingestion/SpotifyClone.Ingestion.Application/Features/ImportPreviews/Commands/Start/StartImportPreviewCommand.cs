using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Commands.Start;

public sealed record StartImportPreviewCommand(
    IReadOnlyList<string> Urls)
    : ICommand<StartImportPreviewCommandResult>;
