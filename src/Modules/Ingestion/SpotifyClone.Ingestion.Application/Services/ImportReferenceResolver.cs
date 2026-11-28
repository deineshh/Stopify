using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Ingestion.Application.Services;

/// <summary>
/// Looks artist and album names up in Catalog for the form. Runs as the current user:
/// a Creator may only use artists they own as main artists, and albums whose main artists they own.
/// </summary>
public sealed class ImportReferenceResolver(
    ICatalogModuleIngestionClient catalog,
    ICurrentUser currentUser)
{
    private const int SearchLimit = 10;

    private readonly ICatalogModuleIngestionClient _catalog = catalog;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<ImportReferenceResolutions> ResolveAsync(
        IEnumerable<string> artistNames,
        IEnumerable<string> albumTitles,
        CancellationToken cancellationToken = default)
    {
        List<ImportArtistNameResolution> artists = [];
        foreach (string name in DistinctNames(artistNames))
        {
            IReadOnlyList<ImportArtistOption> candidates = await SearchArtistsAsync(name, cancellationToken);
            artists.Add(new ImportArtistNameResolution(
                name,
                Classify(name, candidates.Select(c => c.Name)),
                candidates));
        }

        List<ImportAlbumTitleResolution> albums = [];
        foreach (string title in DistinctNames(albumTitles))
        {
            IReadOnlyList<ImportAlbumOption> candidates = await SearchAlbumsAsync(title, cancellationToken);
            albums.Add(new ImportAlbumTitleResolution(
                title,
                Classify(title, candidates.Select(c => c.Title)),
                candidates));
        }

        return new ImportReferenceResolutions(artists, albums);
    }

    public async Task<IReadOnlyList<ImportArtistOption>> SearchArtistsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<CatalogArtistModuleDto>> result = await _catalog.FindArtistsAsync(
            ContainsPattern(query),
            SearchLimit,
            cancellationToken);
        if (result.IsFailure)
        {
            return [];
        }

        string normalized = ImportNameNormalizer.Normalize(query);

        return [.. result.Value
            .OrderByDescending(a => ImportNameNormalizer.Normalize(a.Name) == normalized)
            .ThenBy(a => a.Name.Length)
            .Select(a => new ImportArtistOption(a.Id, a.Name, CanUse(a.OwnerId)))];
    }

    public async Task<IReadOnlyList<ImportAlbumOption>> SearchAlbumsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<CatalogAlbumModuleDto>> result = await _catalog.FindAlbumsAsync(
            ContainsPattern(query),
            SearchLimit,
            cancellationToken);
        if (result.IsFailure)
        {
            return [];
        }

        string normalized = ImportNameNormalizer.Normalize(query);

        return [.. result.Value
            .OrderByDescending(a => ImportNameNormalizer.Normalize(a.Title) == normalized)
            .ThenBy(a => a.Title.Length)
            .Select(a => new ImportAlbumOption(
                a.Id,
                a.Title,
                a.Status,
                a.HasCover,
                CanUse(a.MainArtists),
                [.. a.MainArtists.Select(m => m.Name)]))];
    }

    public bool CanUse(Guid? artistOwnerId)
        => _currentUser.IsInRole(UserRoles.Admin) ||
            artistOwnerId is not null && artistOwnerId == _currentUser.Id;

    public bool CanUse(IEnumerable<CatalogArtistModuleDto> mainArtists)
        => _currentUser.IsInRole(UserRoles.Admin) ||
            mainArtists.All(a => a.OwnerId is not null && a.OwnerId == _currentUser.Id);

    private static string Classify(string name, IEnumerable<string> candidateNames)
    {
        string normalized = ImportNameNormalizer.Normalize(name);
        List<string> candidates = [.. candidateNames];

        if (candidates.Exists(c => ImportNameNormalizer.Normalize(c) == normalized))
        {
            return ImportNameMatch.Matched;
        }

        return candidates.Count > 0
            ? ImportNameMatch.Close
            : ImportNameMatch.Missing;
    }

    private static string ContainsPattern(string query)
        => $"%{ImportNameNormalizer.EscapeLikePattern(query.Trim())}%";

    private static IEnumerable<string> DistinctNames(IEnumerable<string> names)
        => names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .DistinctBy(ImportNameNormalizer.Normalize);
}
