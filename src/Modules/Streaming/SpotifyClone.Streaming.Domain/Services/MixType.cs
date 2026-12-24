namespace SpotifyClone.Streaming.Domain.Services;

/// <summary>The kinds of mixes made for a user.</summary>
public enum MixType
{
    /// <summary>Songs of one kind the user listens to. They get several, one for each kind.</summary>
    Daily = 0,

    /// <summary>What the user plays again and again lately.</summary>
    OnRepeat = 1,

    /// <summary>Songs like the ones the user plays that they have never heard here.</summary>
    Discover = 2,
}
