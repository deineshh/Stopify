using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Catalog_Add_TrackLyrics : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.CreateTable(
            name: "track_lyrics",
            schema: "catalog",
            columns: table => new
            {
                track_id = table.Column<Guid>(type: "uuid", nullable: false),
                lines = table.Column<string>(type: "jsonb", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_track_lyrics", x => x.track_id);
                table.ForeignKey(
                    name: "FK_track_lyrics_tracks_track_id",
                    column: x => x.track_id,
                    principalSchema: "catalog",
                    principalTable: "tracks",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(
            name: "track_lyrics",
            schema: "catalog");
}
