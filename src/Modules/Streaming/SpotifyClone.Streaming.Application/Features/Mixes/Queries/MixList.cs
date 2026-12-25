namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries;

public sealed record MixList(
    IReadOnlyList<MixDetails> Mixes);
