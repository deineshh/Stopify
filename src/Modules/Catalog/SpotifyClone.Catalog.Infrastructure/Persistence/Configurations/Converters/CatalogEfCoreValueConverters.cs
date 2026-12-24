using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SpotifyClone.Catalog.Domain.Aggregates.Albums.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Albums.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Genres.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Moods.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Converters;
using SpotifyClone.Shared.Kernel.Enums;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Configurations.Converters;

internal static class CatalogEfCoreValueConverters
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public static readonly StronglyTypedIdEfCoreConverter<TrackId, Guid> TrackIdConverter = new(
        v => TrackId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<AlbumId, Guid> AlbumIdConverter = new(
        v => AlbumId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<ArtistId, Guid> ArtistIdConverter = new(
        v => ArtistId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<GenreId, Guid> GenreIdConverter = new(
        v => GenreId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<MoodId, Guid> MoodIdConverter = new(
        v => MoodId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<ImageId, Guid> ImageIdConverter = new(
        v => ImageId.From(v));

    public static readonly ValueConverter<UserId?, Guid?> UserIdConverter = new(
        u => u == null ? null : u.Value,
        v => v == null ? null : UserId.From((Guid)v));

    public static readonly ValueConverter<AlbumId?, Guid?> AlbumIdNullableConverter = new(
        a => a == null ? null : a.Value,
        v => v == null ? null : AlbumId.From((Guid)v));

    public static readonly ValueConverter<AudioFileId?, Guid?> AudioFileIdConverter = new(
        f => f == null ? null : f.Value,
        v => v == null ? null : AudioFileId.From((Guid)v));

    public static readonly ValueConverter<AlbumType, string> AlbumTypeConverter = new(
        t =>t.Value,
        v => AlbumType.From(v));

    public static readonly ValueConverter<ImageFileType, string> ImageFileTypeConverter = new(
        t => t.Value,
        v => ImageFileType.From(v));

    public static readonly ValueConverter<TrackStatus, string> TrackStatusConverter = new(
        s => s.Value,
        v => TrackStatus.From(v));

    public static readonly ValueConverter<AlbumStatus, string> AlbumStatusConverter = new(
        s => s.Value,
        v => AlbumStatus.From(v));

    public static readonly ValueConverter<ArtistStatus, string> ArtistStatusConverter = new(
        s => s.Value,
        v => ArtistStatus.From(v));

    /// <summary>The lines of a track's lyrics as a JSON array of { text, startMs } in a jsonb column.</summary>
    public static readonly ValueConverter<LyricsLine[], string> LyricsLinesConverter = new(
        v => SerializeLyricsLines(v),
        v => DeserializeLyricsLines(v));

    public static readonly ValueComparer<LyricsLine[]> LyricsLinesComparer = new(
        (a, b) => a!.SequenceEqual(b!),
        v => v.Aggregate(0, (hash, line) => HashCode.Combine(hash, line.GetHashCode())),
        v => v.ToArray());

    private static string SerializeLyricsLines(LyricsLine[] lines)
        => JsonSerializer.Serialize(lines.Select(l => new StoredLyricsLine(l.Text, l.StartMs)), _json);

    private static LyricsLine[] DeserializeLyricsLines(string json)
        => [.. (JsonSerializer.Deserialize<StoredLyricsLine[]>(json, _json) ?? []).Select(l => new LyricsLine(l.Text, l.StartMs))];

    private sealed record StoredLyricsLine(string Text, int? StartMs);
}
