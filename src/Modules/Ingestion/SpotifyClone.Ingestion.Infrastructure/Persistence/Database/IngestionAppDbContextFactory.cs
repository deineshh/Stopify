using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Database;

internal sealed class IngestionAppDbContextFactory
    : IDesignTimeDbContextFactory<IngestionAppDbContext>
{
    public IngestionAppDbContext CreateDbContext(string[] args)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.Development.json")
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        string? connectionString = configuration.GetConnectionString("MainDb");

        var optionsBuilder = new DbContextOptionsBuilder<IngestionAppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new IngestionAppDbContext(optionsBuilder.Options);
    }
}
