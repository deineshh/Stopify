using SpotifyClone.Catalog.Domain.Exceptions;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Exceptions;

public sealed class InvalidLyricsDomainException(string message)
    : CatalogDomainExceptionBase(message);
