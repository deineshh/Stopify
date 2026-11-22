using FluentValidation;
using Hangfire;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpotifyClone.Ingestion.Application;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Ingestion.Application.Abstractions.Data;
using SpotifyClone.Ingestion.Application.Abstractions.Providers;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Behaviors;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Jobs;
using SpotifyClone.Ingestion.Application.Jobs.Steps;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Infrastructure.Clients;
using SpotifyClone.Ingestion.Infrastructure.Configuration;
using SpotifyClone.Ingestion.Infrastructure.Locks;
using SpotifyClone.Ingestion.Infrastructure.Media;
using SpotifyClone.Ingestion.Infrastructure.Notifications;
using SpotifyClone.Ingestion.Infrastructure.Persistence;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Database;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Queries;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Repositories;
using SpotifyClone.Ingestion.Infrastructure.Previews;
using SpotifyClone.Ingestion.Infrastructure.Processes;
using SpotifyClone.Ingestion.Infrastructure.Providers.YouTube;
using SpotifyClone.Ingestion.Infrastructure.Storage;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Mappers;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;

namespace SpotifyClone.Ingestion.Infrastructure.DependencyInjection;

public static class IngestionModule
{
    public static IServiceCollection AddIngestionModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(
            IngestionApplicationAssemblyReference.Assembly));

        services.AddValidatorsFromAssembly(IngestionApplicationAssemblyReference.Assembly);

        services.AddDbContext<IngestionAppDbContext>(options => options
            .UseNpgsql(
                configuration.GetConnectionString("MainDb"),
                b => b.MigrationsAssembly(typeof(IngestionAppDbContext).Assembly.FullName))
            // The first migration was written by hand, without a model snapshot. Once it is regenerated
            // with `dotnet ef migrations add Ingestion_Initial`, this line can go.
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

        services.Configure<IngestionOptions>(configuration.GetSection(IngestionOptions.SectionName));

        services.AddScoped<IIngestionUnitOfWork, IngestionEfCoreUnitOfWork>();
        services.AddScoped<IImportBatchRepository, ImportBatchEfCoreRepository>();
        services.AddScoped<IImportBatchReadService, ImportBatchEfCoreReadService>();
        services.AddScoped<IDomainExceptionMapper, IngestionDomainExceptionMapper>();

        services.AddScoped<ICatalogModuleIngestionClient, CatalogModuleIngestionClient>();
        services.AddScoped<IStreamingModuleIngestionClient, StreamingModuleIngestionClient>();
        services.AddScoped<ImportReferenceResolver>();
        services.AddScoped<ImportDownloadStep>();
        services.AddScoped<ImportCatalogStep>();

        RegisterExternalServices(services);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IngestionTransactionalPipelineBehavior<,>));
        services.AddTransient<ImportPreviewJob>();
        services.AddTransient<ImportBatchJob>();
        services.AddTransient<ImportWatchdogJob>();
        services.AddTransient<IngestionTempCleanupJob>();

        return services;
    }

    public static void UseIngestionModule(this IApplicationBuilder app)
    {
        using IServiceScope scope = app.ApplicationServices.CreateScope();

        IRecurringJobManager recurringJobManager =
            scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

        recurringJobManager.AddOrUpdate<ImportWatchdogJob>(
            "ingestion-watchdog",
            BackgroundJobQueues.Ingestion,
            job => job.ProcessAsync(CancellationToken.None),
            "*/5 * * * *");

        recurringJobManager.AddOrUpdate<IngestionTempCleanupJob>(
            "ingestion-temp-cleanup",
            BackgroundJobQueues.Ingestion,
            job => job.ProcessAsync(CancellationToken.None),
            Cron.Hourly());
    }

    private static void RegisterExternalServices(IServiceCollection services)
    {
        services.AddSingleton<IProcessRunner, ProcessRunner>();

        // One YouTube provider serves both metadata and audio; Spotify will add a metadata-only provider.
        services.AddSingleton<YouTubeProvider>();
        services.AddSingleton<IMetadataProvider>(sp => sp.GetRequiredService<YouTubeProvider>());
        services.AddSingleton<IAudioSourceProvider>(sp => sp.GetRequiredService<YouTubeProvider>());

        services.AddHttpClient<ICoverImageService, FfmpegCoverImageService>(client
            => client.Timeout = TimeSpan.FromSeconds(30));

        services.AddSingleton<IIngestionFileStorage, LocalIngestionFileStorage>();
        services.AddSingleton<IImportPreviewStore, DistributedCacheImportPreviewStore>();
        services.AddSingleton<IImportBatchLock, HangfireImportBatchLock>();
        services.AddSingleton<IIngestionNotificationClient, SignalRIngestionNotificationClient>();
    }
}
