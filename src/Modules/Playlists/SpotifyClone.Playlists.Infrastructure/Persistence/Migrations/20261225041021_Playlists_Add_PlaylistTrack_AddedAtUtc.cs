using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Playlists.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Playlists_Add_PlaylistTrack_AddedAtUtc : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "added_at_utc",
            schema: "playlists",
            table: "playlist_tracks",
            type: "timestamp with time zone",
            nullable: true);

        // Nobody wrote down when the tracks were added so far: they get the day their playlist was made.
        migrationBuilder.Sql(
            """
            UPDATE playlists.playlist_tracks AS t
            SET added_at_utc = p.created_at_utc
            FROM playlists.playlists AS p
            WHERE p.id = t.playlist_id;
            """);

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "added_at_utc",
            schema: "playlists",
            table: "playlist_tracks",
            type: "timestamp with time zone",
            nullable: false,
            oldClrType: typeof(DateTimeOffset),
            oldType: "timestamp with time zone",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropColumn(
            name: "added_at_utc",
            schema: "playlists",
            table: "playlist_tracks");
}
