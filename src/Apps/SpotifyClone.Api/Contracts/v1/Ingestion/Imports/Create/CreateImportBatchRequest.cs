namespace SpotifyClone.Api.Contracts.v1.Ingestion.Imports.Create;

public sealed record CreateImportBatchRequest
{
    public required IReadOnlyList<ImportArtistRequest> Artists { get; init; }
    public required IReadOnlyList<ImportAlbumRequest> Albums { get; init; }

    /// <summary>Songs in the order they get on their albums.</summary>
    public required IReadOnlyList<ImportItemRequest> Items { get; init; }
}

/// <summary>An existing artist (ExistingArtistId and its name) or a new artist (Name only).</summary>
public sealed record ImportArtistRequest
{
    public required string Key { get; init; }
    public Guid? ExistingArtistId { get; init; }
    public required string Name { get; init; }
}

/// <summary>An existing album (ExistingAlbumId) or a new album with main artists and a cover.</summary>
public sealed record ImportAlbumRequest
{
    public required string Key { get; init; }
    public Guid? ExistingAlbumId { get; init; }
    public required string Title { get; init; }
    public IReadOnlyList<string>? NewMainArtistKeys { get; init; }
    public Guid? CoverImageId { get; init; }
    public string? CoverSourceUrl { get; init; }
}

public sealed record ImportItemRequest
{
    public required string Provider { get; init; }
    public required string ExternalId { get; init; }
    public required string Title { get; init; }
    public required IReadOnlyList<string> MainArtistKeys { get; init; }
    public IReadOnlyList<string> FeaturedArtistKeys { get; init; } = [];
    public required string AlbumKey { get; init; }
    public bool IsExplicit { get; init; }
    public IReadOnlyList<Guid> GenreIds { get; init; } = [];
    public IReadOnlyList<Guid> MoodIds { get; init; } = [];
}
