using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Library.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Library_Add_FollowedUsers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "followed_users",
            schema: "library",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                target_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_followed_users", x => x.id));

        migrationBuilder.CreateIndex(
            name: "IX_followed_users_target_user_id",
            schema: "library",
            table: "followed_users",
            column: "target_user_id");

        migrationBuilder.CreateIndex(
            name: "IX_followed_users_user_id_target_user_id",
            schema: "library",
            table: "followed_users",
            columns: new[] { "user_id", "target_user_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(
            name: "followed_users",
            schema: "library");
}
