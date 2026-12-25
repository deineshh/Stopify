using MediatR;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries.List;

namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries.GetDetails;

internal sealed class GetMixDetailsQueryHandler(
    ISender sender)
    : IQueryHandler<GetMixDetailsQuery, MixDetails>
{
    private readonly ISender _sender = sender;

    public async Task<Result<MixDetails>> Handle(
        GetMixDetailsQuery request,
        CancellationToken cancellationToken)
    {
        Result<MixList> mixesResult = await _sender.Send(new ListMixesQuery(), cancellationToken);
        if (mixesResult.IsFailure)
        {
            return Result.Failure<MixDetails>(mixesResult.Errors);
        }

        MixDetails? mix = mixesResult.Value.Mixes.FirstOrDefault(m => m.Id == request.MixId);

        return mix is null
            ? Result.Failure<MixDetails>(MixErrors.NotFound)
            : mix;
    }
}
