# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

USER root
RUN apt-get update && \
    apt-get install -y ffmpeg curl ca-certificates && \
    apt-get clean && \
    rm -rf /var/lib/apt/lists/*

# Imports from YouTube (Ingestion module): yt-dlp, plus Deno, the JavaScript runtime
# yt-dlp needs for YouTube since 2025.11.12 (its challenge solver ships inside the official binary).
# YouTube changes often break older yt-dlp versions: rebuild without cache to get the newest one,
# or pin a release with --build-arg YT_DLP_VERSION=<release tag>.
ARG YT_DLP_VERSION=latest
ARG TARGETARCH
RUN case "$TARGETARCH" in arm64) asset=yt-dlp_linux_aarch64 ;; *) asset=yt-dlp_linux ;; esac && \
    if [ "$YT_DLP_VERSION" = "latest" ]; \
        then url="https://github.com/yt-dlp/yt-dlp/releases/latest/download/$asset"; \
        else url="https://github.com/yt-dlp/yt-dlp/releases/download/$YT_DLP_VERSION/$asset"; \
    fi && \
    curl -fsSL "$url" -o /usr/local/bin/yt-dlp && \
    chmod a+rx /usr/local/bin/yt-dlp
COPY --from=denoland/deno:bin /deno /usr/local/bin/deno
USER $APP_UID

WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props", "."]
COPY ["Directory.Build.props", "."]
COPY ["src/Apps/SpotifyClone.Api/SpotifyClone.Api.csproj", "src/Apps/SpotifyClone.Api/"]
COPY ["src/Modules/Accounts/SpotifyClone.Accounts.Application/SpotifyClone.Accounts.Application.csproj", "src/Modules/Accounts/SpotifyClone.Accounts.Application/"]
COPY ["src/Shared/BuildingBlocks/SpotifyClone.Shared.BuildingBlocks.Application/SpotifyClone.Shared.BuildingBlocks.Application.csproj", "src/Shared/BuildingBlocks/SpotifyClone.Shared.BuildingBlocks.Application/"]
COPY ["src/Shared/BuildingBlocks/SpotifyClone.Shared.BuildingBlocks.Domain/SpotifyClone.Shared.BuildingBlocks.Domain.csproj", "src/Shared/BuildingBlocks/SpotifyClone.Shared.BuildingBlocks.Domain/"]
COPY ["src/Shared/Kernel/SpotifyClone.Shared.Kernel/SpotifyClone.Shared.Kernel.csproj", "src/Shared/Kernel/SpotifyClone.Shared.Kernel/"]
COPY ["src/Modules/Accounts/SpotifyClone.Accounts.Domain/SpotifyClone.Accounts.Domain.csproj", "src/Modules/Accounts/SpotifyClone.Accounts.Domain/"]
COPY ["src/Modules/Accounts/SpotifyClone.Accounts.Infrastructure/SpotifyClone.Accounts.Infrastructure.csproj", "src/Modules/Accounts/SpotifyClone.Accounts.Infrastructure/"]
COPY ["src/Shared/BuildingBlocks/SpotifyClone.Shared.BuildingBlocks.Infrastructure/SpotifyClone.Shared.BuildingBlocks.Infrastructure.csproj", "src/Shared/BuildingBlocks/SpotifyClone.Shared.BuildingBlocks.Infrastructure/"]
RUN dotnet restore "./src/Apps/SpotifyClone.Api/SpotifyClone.Api.csproj"
COPY . .
WORKDIR "/src/src/Apps/SpotifyClone.Api"
RUN dotnet build "./SpotifyClone.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./SpotifyClone.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

USER root
RUN mkdir -p /app/wwwroot/audio /app/wwwroot/temp /app/wwwroot/temp/conversion /app/wwwroot/temp/ingestion && \
    chmod -R 777 /app/wwwroot
USER $APP_UID

ENTRYPOINT ["dotnet", "SpotifyClone.Api.dll"]