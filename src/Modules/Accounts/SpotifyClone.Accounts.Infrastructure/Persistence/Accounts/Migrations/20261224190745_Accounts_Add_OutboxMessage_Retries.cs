using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Accounts.Infrastructure.Persistence.Accounts.Migrations;

/// <inheritdoc />
public partial class Accounts_Add_OutboxMessage_Retries : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "failed_attempts",
            schema: "accounts",
            table: "outbox_messages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "retry_on",
            schema: "accounts",
            table: "outbox_messages",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "failed_attempts",
            schema: "accounts",
            table: "outbox_messages");

        migrationBuilder.DropColumn(
            name: "retry_on",
            schema: "accounts",
            table: "outbox_messages");
    }
}
