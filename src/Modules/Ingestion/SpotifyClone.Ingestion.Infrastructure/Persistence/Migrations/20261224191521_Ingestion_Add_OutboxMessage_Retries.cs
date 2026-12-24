using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Ingestion_Add_OutboxMessage_Retries : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "failed_attempts",
            schema: "ingestion",
            table: "outbox_messages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "retry_on",
            schema: "ingestion",
            table: "outbox_messages",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "failed_attempts",
            schema: "ingestion",
            table: "outbox_messages");

        migrationBuilder.DropColumn(
            name: "retry_on",
            schema: "ingestion",
            table: "outbox_messages");
    }
}
