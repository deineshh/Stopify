namespace SpotifyClone.Streaming.Application.Abstractions.Services.Models;

public static class PlaybackControlActions
{
    public const string Play = "play";
    public const string Resume = "resume";
    public const string Pause = "pause";
    public const string Next = "next";
    public const string Previous = "previous";
    public const string Seek = "seek";
    public const string Shuffle = "shuffle";
    public const string Repeat = "repeat";
    public const string Volume = "volume";

    public static readonly IReadOnlyList<string> All =
        [ Play, Resume, Pause, Next, Previous, Seek, Shuffle, Repeat, Volume ];
}
