using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QubaGarden.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoomPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "site_sections",
                columns: new[] { "key", "media_ids", "updated_at", "version" },
                values: new object[,]
                {
                    { 11, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 12, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 13, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 14, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 15, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 21, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 22, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 23, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 24, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 25, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 26, new List<Guid>(), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "site_sections",
                keyColumn: "key",
                keyValue: 26);
        }
    }
}
