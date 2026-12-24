using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QubaGarden.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FeedUrlsFromConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "import_url_encrypted",
                table: "channel_listings");

            migrationBuilder.InsertData(
                table: "channel_listings",
                columns: new[] { "id", "channel", "consecutive_failures", "created_at", "export_token_hash", "external_id", "is_active", "last_error", "last_synced_at", "unit_id" },
                values: new object[,]
                {
                    { new Guid("019b0000-0000-7000-8000-000000000001"), 1, 0, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "1721700918778425393", true, null, null, 1 },
                    { new Guid("019b0000-0000-7000-8000-000000000002"), 1, 0, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "1720411060516391898", true, null, null, 2 },
                    { new Guid("019b0000-0000-7000-8000-000000000003"), 1, 0, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "1726596390666088734", true, null, null, 3 },
                    { new Guid("019b0000-0000-7000-8000-000000000004"), 2, 0, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "booking-floor1", true, null, null, 1 },
                    { new Guid("019b0000-0000-7000-8000-000000000005"), 2, 0, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "booking-floor2", true, null, null, 2 },
                    { new Guid("019b0000-0000-7000-8000-000000000006"), 3, 0, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "5612363", true, null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000006"));

            migrationBuilder.AddColumn<string>(
                name: "import_url_encrypted",
                table: "channel_listings",
                type: "text",
                nullable: true);
        }
    }
}
