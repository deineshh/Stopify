using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;

/// <summary>A playlist of the Playlists module.</summary>
public sealed record PlaylistId : StronglyTypedId<Guid>
{
    private PlaylistId(Guid value)
        : base(value)
    {
    }

    public static PlaylistId From(Guid value)
        => new(value);
}
