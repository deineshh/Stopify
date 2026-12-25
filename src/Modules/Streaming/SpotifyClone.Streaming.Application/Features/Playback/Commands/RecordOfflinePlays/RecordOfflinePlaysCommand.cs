using SpotifyClone.Streaming.Application.Abstractions;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;

public sealed record RecordOfflinePlaysCommand(
    IReadOnlyList<OfflinePlay> Plays)
    : IStreamingPersistentCommand<RecordOfflinePlaysCommandResult>;
