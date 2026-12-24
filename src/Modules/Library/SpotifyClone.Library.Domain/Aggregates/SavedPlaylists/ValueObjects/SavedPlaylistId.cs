using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;

public sealed record SavedPlaylistId : StronglyTypedId<Guid>
{
    private SavedPlaylistId(Guid value)
        : base(value)
    {
    }

    public static SavedPlaylistId New()
        => new(Guid.NewGuid());

    public static SavedPlaylistId From(Guid value)
        => new(value);
}
