using SpotifyClone.Ingestion.Application.Abstractions;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Create;

/// <summary>The import form's Save: every artist and album name resolved, and the songs in album order.</summary>
public sealed record CreateImportBatchCommand(
    IReadOnlyList<ImportArtistInput> Artists,
    IReadOnlyList<ImportAlbumInput> Albums,
    IReadOnlyList<ImportItemInput> Items)
    : IIngestionPersistentCommand<CreateImportBatchCommandResult>;

/// <summary>An existing artist (ExistingArtistId set, Name is its catalog name) or a new one named Name.</summary>
public sealed record ImportArtistInput(
    string Key,
    Guid? ExistingArtistId,
    string Name);

/// <summary>An existing album (ExistingAlbumId set) or a new one with a title, main artists and a cover.</summary>
public sealed record ImportAlbumInput(
    string Key,
    Guid? ExistingAlbumId,
    string Title,
    IReadOnlyList<string>? NewMainArtistKeys,
    Guid? CoverImageId,
    string? CoverSourceUrl);

public sealed record ImportItemInput(
    string Provider,
    string ExternalId,
    string Title,
    IReadOnlyList<string> MainArtistKeys,
    IReadOnlyList<string> FeaturedArtistKeys,
    string AlbumKey,
    bool IsExplicit,
    IReadOnlyList<Guid> GenreIds,
    IReadOnlyList<Guid> MoodIds);
