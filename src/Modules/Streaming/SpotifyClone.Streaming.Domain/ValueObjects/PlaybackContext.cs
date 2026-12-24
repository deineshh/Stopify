using System.Text.RegularExpressions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Streaming.Domain.Exceptions;

namespace SpotifyClone.Streaming.Domain.ValueObjects;

public sealed record PlaybackContext
    : ValueObject
{
    public const string AlbumType = "album";
    public const string PlaylistType = "playlist";
    public const string ArtistType = "artist";
    public const string GenreType = "genre";
    public const string MoodType = "mood";
    public const string RadioType = "radio";
    public const string MixType = "mix";
    public const string SearchType = "search";

    public static readonly IEnumerable<string> Types =
        [ AlbumType, PlaylistType, ArtistType, GenreType, MoodType, RadioType, MixType, SearchType ];

    /// <summary>The ones that play something with an ID of its own.</summary>
    private static readonly IEnumerable<string> ExternalTypes =
        [ AlbumType, PlaylistType, ArtistType, GenreType, MoodType, RadioType, MixType ];

    public string Type { get; init; } = null!;
    public Guid? ExternalId { get; init; }

    public static PlaybackContext Album(Guid id) => new(AlbumType, id);
    public static PlaybackContext Playlist(Guid id) => new(PlaylistType, id);
    public static PlaybackContext Artist(Guid id) => new(ArtistType, id);
    public static PlaybackContext Genre(Guid id) => new(GenreType, id);
    public static PlaybackContext Mood(Guid id) => new(MoodType, id);
    /// <summary>Songs similar to a track.</summary>
    public static PlaybackContext Radio(Guid trackId) => new(RadioType, trackId);
    /// <summary>One of the mixes made for the user.</summary>
    public static PlaybackContext Mix(Guid id) => new(MixType, id);
    public static PlaybackContext Search() => new(SearchType, null);

    public static PlaybackContext From(string type, Guid? externalId)
    {
        string normalizedType = Regex.Replace(type.Trim().ToLowerInvariant(), @"[^0-9A-Za-z]", string.Empty);

        if (ExternalTypes.Contains(normalizedType) && externalId is null)
        {
            throw new InvalidPlaybackContextDomainException(
                $"{type} context must have an external ID.");
        }

        return normalizedType switch
        {
            AlbumType => Album(externalId!.Value),
            PlaylistType => Playlist(externalId!.Value),
            ArtistType => Artist(externalId!.Value),
            GenreType => Genre(externalId!.Value),
            MoodType => Mood(externalId!.Value),
            RadioType => Radio(externalId!.Value),
            MixType => Mix(externalId!.Value),
            SearchType => Search(),
            _ => throw new InvalidPlaybackContextDomainException($"Invalid context type {type}.")
        };
    }

    public static bool IsValid(string type, Guid? externalId)
    {
        string normalizedType = Regex.Replace(type.Trim().ToLowerInvariant(), @"[^0-9A-Za-z]", string.Empty);

        if (ExternalTypes.Contains(normalizedType) && externalId is null)
        {
            return false;
        }

        return Types.Contains(normalizedType);
    }

    private PlaybackContext(string type, Guid? externalId)
    {
        Type = type;
        ExternalId = externalId;
    }

    private PlaybackContext()
    {
    }
}
