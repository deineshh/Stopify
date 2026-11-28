using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Ingestion_Add_Failure_Details : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // "[]", not EF's usual "" for a required string: '' is not valid jsonb.
        migrationBuilder.AddColumn<string>(
            name: "failure_errors",
            schema: "ingestion",
            table: "import_items",
            type: "jsonb",
            nullable: false,
            defaultValue: "[]");

        migrationBuilder.AddColumn<string>(
            name: "failure_stage",
            schema: "ingestion",
            table: "import_items",
            type: "character varying(30)",
            maxLength: 30,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "failure_errors",
            schema: "ingestion",
            table: "import_items");

        migrationBuilder.DropColumn(
            name: "failure_stage",
            schema: "ingestion",
            table: "import_items");
    }
}
