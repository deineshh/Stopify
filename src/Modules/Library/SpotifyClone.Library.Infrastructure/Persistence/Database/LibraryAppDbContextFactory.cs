using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SpotifyClone.Library.Infrastructure.Persistence.Database;

internal sealed class LibraryAppDbContextFactory
    : IDesignTimeDbContextFactory<LibraryAppDbContext>
{
    public LibraryAppDbContext CreateDbContext(string[] args)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.Development.json")
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        string? connectionString = configuration.GetConnectionString("MainDb");

        var optionsBuilder = new DbContextOptionsBuilder<LibraryAppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new LibraryAppDbContext(optionsBuilder.Options);
    }
}
