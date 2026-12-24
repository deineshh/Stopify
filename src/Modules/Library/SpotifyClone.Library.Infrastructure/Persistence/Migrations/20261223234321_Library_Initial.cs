using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Library.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Library_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "library");

        migrationBuilder.CreateTable(
            name: "followed_artists",
            schema: "library",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                artist_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_followed_artists", x => x.id));

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "library",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                content = table.Column<string>(type: "text", nullable: false),
                occured_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                processed_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                error = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_outbox_messages", x => x.id));

        migrationBuilder.CreateTable(
            name: "saved_albums",
            schema: "library",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                album_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_saved_albums", x => x.id));

        migrationBuilder.CreateIndex(
            name: "IX_followed_artists_user_id_artist_id",
            schema: "library",
            table: "followed_artists",
            columns: new[] { "user_id", "artist_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_outbox_messages_processed_on",
            schema: "library",
            table: "outbox_messages",
            column: "processed_on");

        migrationBuilder.CreateIndex(
            name: "IX_saved_albums_user_id_album_id",
            schema: "library",
            table: "saved_albums",
            columns: new[] { "user_id", "album_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "followed_artists",
            schema: "library");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "library");

        migrationBuilder.DropTable(
            name: "saved_albums",
            schema: "library");
    }
}
