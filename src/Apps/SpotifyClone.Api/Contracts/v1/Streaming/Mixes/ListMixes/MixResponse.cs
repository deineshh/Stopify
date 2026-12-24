using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Models;

namespace SpotifyClone.Api.Contracts.v1.Streaming.Mixes.ListMixes;

public sealed record MixResponse(
    Guid Id,
    string Type,
    int Number,
    IEnumerable<ArtistSummary> Artists,
    ImageMetadataDetails? Cover);
