using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Database;

#nullable disable

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
[DbContext(typeof(IngestionAppDbContext))]
[Migration("20261122120000_Ingestion_Initial")]
public partial class Ingestion_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "ingestion");

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "ingestion",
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
            name: "import_batches",
            schema: "ingestion",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                requested_by = table.Column<Guid>(type: "uuid", nullable: false),
                requested_by_role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                publish_anyway_requested = table.Column<bool>(type: "boolean", nullable: false),
                completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_import_batches", x => x.id));

        migrationBuilder.CreateTable(
            name: "import_album_resolutions",
            schema: "ingestion",
            columns: table => new
            {
                batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                existing_album_id = table.Column<Guid>(type: "uuid", nullable: true),
                new_title = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: true),
                new_main_artist_keys = table.Column<string[]>(type: "text[]", nullable: false),
                was_published = table.Column<bool>(type: "boolean", nullable: false),
                needs_cover = table.Column<bool>(type: "boolean", nullable: false),
                cover_source_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                cover_image_id = table.Column<Guid>(type: "uuid", nullable: true),
                is_cover_linked = table.Column<bool>(type: "boolean", nullable: false),
                is_unpublished = table.Column<bool>(type: "boolean", nullable: false),
                created_album_id = table.Column<Guid>(type: "uuid", nullable: true),
                status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_album_resolutions", x => new { x.batch_id, x.key });
                table.ForeignKey(
                    name: "FK_import_album_resolutions_import_batches_batch_id",
                    column: x => x.batch_id,
                    principalSchema: "ingestion",
                    principalTable: "import_batches",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "import_artist_resolutions",
            schema: "ingestion",
            columns: table => new
            {
                batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                existing_artist_id = table.Column<Guid>(type: "uuid", nullable: true),
                new_name = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                created_artist_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_artist_resolutions", x => new { x.batch_id, x.key });
                table.ForeignKey(
                    name: "FK_import_artist_resolutions_import_batches_batch_id",
                    column: x => x.batch_id,
                    principalSchema: "ingestion",
                    principalTable: "import_batches",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "import_items",
            schema: "ingestion",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                position = table.Column<int>(type: "integer", nullable: false),
                source_provider = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                source_external_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                title = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                main_artist_keys = table.Column<string[]>(type: "text[]", nullable: false),
                featured_artist_keys = table.Column<string[]>(type: "text[]", nullable: false),
                album_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                is_explicit = table.Column<bool>(type: "boolean", nullable: false),
                genre_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                mood_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                failure_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                attempts = table.Column<int>(type: "integer", nullable: false),
                local_file_path = table.Column<string>(type: "text", nullable: true),
                track_id = table.Column<Guid>(type: "uuid", nullable: true),
                audio_asset_id = table.Column<Guid>(type: "uuid", nullable: true),
                status_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_items", x => x.id);
                table.ForeignKey(
                    name: "FK_import_items_import_batches_batch_id",
                    column: x => x.batch_id,
                    principalSchema: "ingestion",
                    principalTable: "import_batches",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_outbox_messages_processed_on",
            schema: "ingestion",
            table: "outbox_messages",
            column: "processed_on");

        migrationBuilder.CreateIndex(
            name: "IX_import_batches_requested_by",
            schema: "ingestion",
            table: "import_batches",
            column: "requested_by");

        migrationBuilder.CreateIndex(
            name: "IX_import_items_batch_id",
            schema: "ingestion",
            table: "import_items",
            column: "batch_id");

        migrationBuilder.CreateIndex(
            name: "IX_import_items_track_id",
            schema: "ingestion",
            table: "import_items",
            column: "track_id");

        migrationBuilder.CreateIndex(
            name: "IX_import_items_audio_asset_id",
            schema: "ingestion",
            table: "import_items",
            column: "audio_asset_id");

        migrationBuilder.CreateIndex(
            name: "IX_import_items_source_provider_source_external_id",
            schema: "ingestion",
            table: "import_items",
            columns: ["source_provider", "source_external_id"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "ingestion");

        migrationBuilder.DropTable(
            name: "import_album_resolutions",
            schema: "ingestion");

        migrationBuilder.DropTable(
            name: "import_artist_resolutions",
            schema: "ingestion");

        migrationBuilder.DropTable(
            name: "import_items",
            schema: "ingestion");

        migrationBuilder.DropTable(
            name: "import_batches",
            schema: "ingestion");
    }
}
