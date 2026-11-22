namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

/// <summary>For every distinct artist and album name in the form: how well it matches the catalog, and what can be picked.</summary>
public sealed record ImportReferenceResolutions(
    IReadOnlyList<ImportArtistNameResolution> Artists,
    IReadOnlyList<ImportAlbumTitleResolution> Albums);

public sealed record ImportArtistNameResolution(
    string Name,
    string Match,
    IReadOnlyList<ImportArtistOption> Candidates);

public sealed record ImportAlbumTitleResolution(
    string Title,
    string Match,
    IReadOnlyList<ImportAlbumOption> Candidates);

public sealed record ImportArtistOption(
    Guid Id,
    string Name,
    bool CanUseAsMainArtist);

public sealed record ImportAlbumOption(
    Guid Id,
    string Title,
    string Status,
    bool HasCover,
    bool CanUse,
    IReadOnlyList<string> MainArtistNames);
