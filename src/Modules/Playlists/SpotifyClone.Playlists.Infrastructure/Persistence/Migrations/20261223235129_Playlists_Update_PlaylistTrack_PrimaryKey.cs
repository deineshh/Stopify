using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Playlists.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Playlists_Update_PlaylistTrack_PrimaryKey : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_playlist_tracks",
            schema: "playlists",
            table: "playlist_tracks");

        migrationBuilder.AddPrimaryKey(
            name: "PK_playlist_tracks",
            schema: "playlists",
            table: "playlist_tracks",
            columns: new[] { "playlist_id", "track_id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_playlist_tracks",
            schema: "playlists",
            table: "playlist_tracks");

        migrationBuilder.AddPrimaryKey(
            name: "PK_playlist_tracks",
            schema: "playlists",
            table: "playlist_tracks",
            column: "track_id");
    }
}
