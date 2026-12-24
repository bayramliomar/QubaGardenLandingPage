using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QubaGarden.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WriteImportedBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_calendar_blocks_channel_uid",
                table: "calendar_blocks");

            migrationBuilder.UpdateData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000004"),
                column: "external_id",
                value: "1690478501");

            migrationBuilder.UpdateData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000005"),
                column: "external_id",
                value: "1690478502");

            migrationBuilder.CreateIndex(
                name: "ux_calendar_blocks_channel_unit_uid",
                table: "calendar_blocks",
                columns: new[] { "source_channel", "unit_id", "external_uid" },
                unique: true,
                filter: "external_uid IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_calendar_blocks_channel_unit_uid",
                table: "calendar_blocks");

            migrationBuilder.UpdateData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000004"),
                column: "external_id",
                value: "booking-floor1");

            migrationBuilder.UpdateData(
                table: "channel_listings",
                keyColumn: "id",
                keyValue: new Guid("019b0000-0000-7000-8000-000000000005"),
                column: "external_id",
                value: "booking-floor2");

            migrationBuilder.CreateIndex(
                name: "ux_calendar_blocks_channel_uid",
                table: "calendar_blocks",
                columns: new[] { "source_channel", "external_uid" },
                unique: true,
                filter: "external_uid IS NOT NULL");
        }
    }
}
