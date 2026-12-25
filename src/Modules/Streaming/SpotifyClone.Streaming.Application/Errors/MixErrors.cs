using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Streaming.Application.Errors;

public static class MixErrors
{
    public static readonly Error NotFound = CommonErrors.NotFound(
        "Mix", "Mix");

    public static readonly Error NotLoggedIn = new(
        "Mix.NotLoggedIn",
        "User is not authenticated.");
}
