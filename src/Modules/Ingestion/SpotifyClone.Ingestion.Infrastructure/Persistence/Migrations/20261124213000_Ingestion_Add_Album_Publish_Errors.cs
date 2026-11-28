using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Ingestion_Add_Album_Publish_Errors : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
        // "[]", not EF's usual "" for a required string: '' is not valid jsonb.
        => migrationBuilder.AddColumn<string>(
            name: "publish_errors",
            schema: "ingestion",
            table: "import_album_resolutions",
            type: "jsonb",
            nullable: false,
            defaultValue: "[]");

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropColumn(
            name: "publish_errors",
            schema: "ingestion",
            table: "import_album_resolutions");
}
