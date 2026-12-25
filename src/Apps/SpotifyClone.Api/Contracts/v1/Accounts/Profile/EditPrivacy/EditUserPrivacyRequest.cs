namespace SpotifyClone.Api.Contracts.v1.Accounts.Profile.EditPrivacy;

public sealed record EditUserPrivacyRequest
{
    public required bool SharesListeningActivity { get; init; }
}
