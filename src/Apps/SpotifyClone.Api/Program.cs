using System.Text;
using Hangfire;
using Hangfire.Redis.StackExchange;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using SpotifyClone.Accounts.Infrastructure.DependencyInjection;
using SpotifyClone.Accounts.Infrastructure.Persistence.Accounts.Database;
using SpotifyClone.Accounts.Infrastructure.Persistence.Accounts.Initialization;
using SpotifyClone.Accounts.Infrastructure.Persistence.Identity;
using SpotifyClone.Accounts.Infrastructure.Persistence.Identity.Database;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Billing.Infrastructure.DependencyInjection;
using SpotifyClone.Billing.Infrastructure.Persistence.Database;
using SpotifyClone.Catalog.Infrastructure.DependencyInjection;
using SpotifyClone.Catalog.Infrastructure.Persistence.Database;
using SpotifyClone.Catalog.Infrastructure.Persistence.Initialization;
using SpotifyClone.Ingestion.Infrastructure.DependencyInjection;
using SpotifyClone.Ingestion.Infrastructure.Notifications;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Database;
using SpotifyClone.Library.Infrastructure.DependencyInjection;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Playlists.Infrastructure.DependencyInjection;
using SpotifyClone.Playlists.Infrastructure.Persistence.Database;
using SpotifyClone.Search.Infrastructure.DependencyInjection;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;

using SpotifyClone.Shared.BuildingBlocks.Infrastructure.DependencyInjection;
using SpotifyClone.Streaming.Infrastructure.DependencyInjection;
using SpotifyClone.Streaming.Infrastructure.Notifications;
using SpotifyClone.Streaming.Infrastructure.Persistence.Database;
using Xabe.FFmpeg;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddBuildingBlocks(builder.Configuration);
builder.Services.AddAccountsModule(builder.Configuration);
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddStreamingModule(builder.Configuration);
builder.Services.AddPlaylistsModule(builder.Configuration);
builder.Services.AddBillingModule(builder.Configuration);
builder.Services.AddSearchModule(builder.Configuration);
builder.Services.AddIngestionModule(builder.Configuration);
builder.Services.AddLibraryModule(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();

builder.Services.AddHttpContextAccessor();

builder.Services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseRedisStorage(builder.Configuration.GetConnectionString("Redis")));

// One server per queue: imports and ffmpeg conversions get their own small worker pools,
// so they never take the workers the outbox processors need.
builder.Services.AddHangfireServer(options =>
{
    options.ServerName = $"{Environment.MachineName}:{BackgroundJobQueues.Default}";
    options.Queues = [BackgroundJobQueues.Default];
});
builder.Services.AddHangfireServer(options =>
{
    options.ServerName = $"{Environment.MachineName}:{BackgroundJobQueues.Ingestion}";
    options.Queues = [BackgroundJobQueues.Ingestion];
    options.WorkerCount = 2;
});
builder.Services.AddHangfireServer(options =>
{
    options.ServerName = $"{Environment.MachineName}:{BackgroundJobQueues.Media}";
    options.Queues = [BackgroundJobQueues.Media];
    options.WorkerCount = 2;
});

builder.Services.AddSignalR();

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]!)),

            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                StringValues accessToken = context.Request.Query["access_token"];

                PathString path = context.HttpContext.Request.Path;

                // 3. ПЕРЕВІРКА: Ми допомагаємо ТІЛЬКИ SignalR запитам
                if (!string.IsNullOrEmpty(accessToken) &&
                    (path.StartsWithSegments("/hubs/streaming") || path.StartsWithSegments("/hubs/ingestion")))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    })
    .AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
    });

builder.Services.AddAuthorization(options
    => options.AddPolicy(
        "EmailConfirmedPolicy",
        policy => policy.RequireClaim("email_confirmed", "true")));

builder.Services.AddHealthChecks();

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiterPerClient("verification-limits", permitLimit: 5, TimeSpan.FromMinutes(15));
    options.AddFixedWindowLimiterPerClient("send-limits", permitLimit: 3, TimeSpan.FromHours(1));
    options.AddFixedWindowLimiterPerClient("login-limits", permitLimit: 5, TimeSpan.FromMinutes(15));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// The client's IP address, when the request comes through a proxy in one of these networks.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.ForwardLimit = null;
    foreach (string network in builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }
});

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddCors(options =>
options.AddPolicy(name: "DevCors",
        policy => policy.WithOrigins(
            "https://localhost:4200",
            "http://localhost:4200",
            "http://localhost:5000",
            "https://localhost:5000",
            "http://localhost:8080",
            "https://localhost:8080")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true")
{
    FFmpeg.SetExecutablesPath("/usr/bin");
}
else
{
    string? ffmpegPath = builder.Configuration["FFmpegConfig:ExecutablesPath"];
    if (!string.IsNullOrEmpty(ffmpegPath))
    {
        FFmpeg.SetExecutablesPath(ffmpegPath);
    }
}

WebApplication app = builder.Build();

app.UseForwardedHeaders();

var provider = new FileExtensionContentTypeProvider();
provider.Mappings[".m3u8"] = "application/vnd.apple.mpegurl";
provider.Mappings[".mpd"] = "application/dash+xml";
provider.Mappings[".m4s"] = "video/iso.segment";

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = provider
});

app.MapStaticAssets();

app.UseRouting();

app.UseRateLimiter();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHub<StreamingHub>("/hubs/streaming");
app.MapHub<IngestionHub>("/hubs/ingestion");

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
// For the web app, to find out whether it's back online: a proxy only sends /api and /hubs here.
app.MapHealthChecks("/api/v1/health");

app.MapControllers();

app.UseCors("DevCors");

if (app.Environment.IsDevelopment())
{
    using (IServiceScope scope = app.Services.CreateScope())
    {
        IServiceProvider services = scope.ServiceProvider;

        AccountsAppDbContext accountsDb = services.GetRequiredService<AccountsAppDbContext>();
        await accountsDb.Database.MigrateAsync();

        IdentityAppDbContext identityDb = services.GetRequiredService<IdentityAppDbContext>();
        await identityDb.Database.MigrateAsync();

        StreamingAppDbContext streamingDb = services.GetRequiredService<StreamingAppDbContext>();
        await streamingDb.Database.MigrateAsync();

        CatalogAppDbContext catalogDb = services.GetRequiredService<CatalogAppDbContext>();
        await catalogDb.Database.MigrateAsync();

        PlaylistsAppDbContext playlistsDb = services.GetRequiredService<PlaylistsAppDbContext>();
        await playlistsDb.Database.MigrateAsync();

        BillingAppDbContext billingDb = services.GetRequiredService<BillingAppDbContext>();
        await billingDb.Database.MigrateAsync();

        IngestionAppDbContext ingestionDb = services.GetRequiredService<IngestionAppDbContext>();
        await ingestionDb.Database.MigrateAsync();

        LibraryAppDbContext libraryDb = services.GetRequiredService<LibraryAppDbContext>();
        await libraryDb.Database.MigrateAsync();
    }

    app.UseHttpsRedirection();
    app.UseDeveloperExceptionPage();

    app.MapHangfireDashboardWithNoAuthorizationFilters();

    app.MapOpenApi();
    app.MapScalarApiReference(options
        => options
            .WithTitle("SpotifyClone API")
            .WithTheme(ScalarTheme.Moon)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient)
    );
}

await app.UseAccountsModule();
using (IServiceScope scope = app.Services.CreateScope())
{
    // The sample catalog is created as the seeded admin, found by email. Without that account
    // only the sample data is skipped: every module still starts and registers its jobs.
    UserManager<ApplicationUser> userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();
    ApplicationUser? seededAdmin = await userManager.FindByEmailAsync(AccountsSeeder.AdminEmail);
    if (seededAdmin is null)
    {
        app.Logger.LogWarning(
            "The seeded admin {AdminEmail} was not found; skipping the sample catalog.",
            AccountsSeeder.AdminEmail);
    }
    else
    {
        ICurrentUser currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();
        currentUser.SetUser(seededAdmin.Id, UserRoles.Admin, true);
    }

    await app.UseCatalogModule(seedSampleData: seededAdmin is not null);
    // Seeds audio for the tracks the catalog seeding created (none when it was skipped).
    await app.UseStreamingModule(CatalogSeeder.Tracks);
    await app.UsePlaylistsModule();
    await app.UseSearchModule();
}
app.UseBillingModule();
app.UseIngestionModule();

await app.RunAsync();
