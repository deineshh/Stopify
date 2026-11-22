using System.Linq.Expressions;

namespace SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;

public interface IBackgroundJobService
{
    void Enqueue<T>(Expression<Func<T, Task>> methodCall);

    void Enqueue<T>(string queue, Expression<Func<T, Task>> methodCall);

    void Schedule<T>(string queue, Expression<Func<T, Task>> methodCall, TimeSpan delay);
}
