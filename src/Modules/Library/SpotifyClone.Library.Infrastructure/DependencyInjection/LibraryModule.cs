using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpotifyClone.Library.Application;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Behaviors;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Infrastructure.Persistence;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Library.Infrastructure.Persistence.Queries;
using SpotifyClone.Library.Infrastructure.Persistence.Repositories;

namespace SpotifyClone.Library.Infrastructure.DependencyInjection;

public static class LibraryModule
{
    public static IServiceCollection AddLibraryModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(
            LibraryApplicationAssemblyReference.Assembly));

        services.AddValidatorsFromAssembly(LibraryApplicationAssemblyReference.Assembly);

        services.AddDbContext<LibraryAppDbContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("MainDb"),
            b => b.MigrationsAssembly(typeof(LibraryAppDbContext).Assembly.FullName)));

        services.AddScoped<ILibraryUnitOfWork, LibraryEfCoreUnitOfWork>();

        services.AddScoped<ISavedAlbumRepository, SavedAlbumEfCoreRepository>();
        services.AddScoped<ISavedPlaylistRepository, SavedPlaylistEfCoreRepository>();
        services.AddScoped<IFollowedArtistRepository, FollowedArtistEfCoreRepository>();
        services.AddScoped<IFollowedUserRepository, FollowedUserEfCoreRepository>();

        services.AddScoped<ISavedAlbumReadService, SavedAlbumEfCoreReadService>();
        services.AddScoped<ISavedPlaylistReadService, SavedPlaylistEfCoreReadService>();
        services.AddScoped<IFollowedArtistReadService, FollowedArtistEfCoreReadService>();
        services.AddScoped<IFollowedUserReadService, FollowedUserEfCoreReadService>();

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LibraryTransactionalPipelineBehavior<,>));

        return services;
    }
}
