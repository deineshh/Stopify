using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Library.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Library_Add_SavedPlaylists : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "saved_playlists",
            schema: "library",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                playlist_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_saved_playlists", x => x.id));

        migrationBuilder.CreateIndex(
            name: "IX_saved_playlists_user_id_playlist_id",
            schema: "library",
            table: "saved_playlists",
            columns: new[] { "user_id", "playlist_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(
            name: "saved_playlists",
            schema: "library");
}
