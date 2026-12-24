using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpotifyClone.Streaming.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Streaming_Add_PlaybackHistoryEntry_TrackId_PlayedAtUtc_Index : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.CreateIndex(
            name: "IX_playback_history_entries_track_id_played_at_utc",
            schema: "streaming",
            table: "playback_history_entries",
            columns: new[] { "track_id", "played_at_utc" });

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropIndex(
            name: "IX_playback_history_entries_track_id_played_at_utc",
            schema: "streaming",
            table: "playback_history_entries");
}
