using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QubaGarden.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdminPanel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "admin_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    password_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    protected_totp_secret = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    last_totp_step = table.Column<long>(type: "bigint", nullable: false),
                    recovery_code_hashes = table.Column<List<string>>(type: "text[]", nullable: false),
                    failed_attempts = table.Column<int>(type: "integer", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    setup_token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    setup_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    pending_totp_secret = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_accounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "admin_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_sessions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "media_assets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    location = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_assets", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "site_section_revisions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    section_key = table.Column<int>(type: "integer", nullable: false),
                    media_ids = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                    replaced_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    replaced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_section_revisions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "site_sections",
                columns: table => new
                {
                    key = table.Column<int>(type: "integer", nullable: false),
                    media_ids = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_sections", x => x.key);
                });

            migrationBuilder.InsertData(
                table: "media_assets",
                columns: new[] { "id", "created_at", "kind", "location", "size_bytes" },
                values: new object[,]
                {
                    { new Guid("00000001-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/videos/cover.mp4", 0L },
                    { new Guid("00000002-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/videos/Winter_1.mp4", 0L },
                    { new Guid("00000003-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/videos/Winter_2.mp4", 0L },
                    { new Guid("00000004-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/videos/waterfall.mp4", 0L },
                    { new Guid("00000064-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-0-optimized.jpg", 0L },
                    { new Guid("00000065-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-1-optimized.jpg", 0L },
                    { new Guid("00000066-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-2-optimized.jpg", 0L },
                    { new Guid("00000067-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-3-optimized.jpg", 0L },
                    { new Guid("00000068-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-4-optimized.jpg", 0L },
                    { new Guid("00000069-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-5-optimized.jpg", 0L },
                    { new Guid("0000006a-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-6-optimized.jpg", 0L },
                    { new Guid("0000006b-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-7-optimized.jpg", 0L },
                    { new Guid("0000006c-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-8-optimized.jpg", 0L },
                    { new Guid("0000006d-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-9-optimized.jpg", 0L },
                    { new Guid("0000006e-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-10-optimized.jpg", 0L },
                    { new Guid("0000006f-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-11-optimized.jpg", 0L },
                    { new Guid("00000070-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-12-optimized.jpg", 0L },
                    { new Guid("00000071-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-13-optimized.jpg", 0L },
                    { new Guid("00000073-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-15-optimized.jpg", 0L },
                    { new Guid("00000074-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-16-optimized.jpg", 0L },
                    { new Guid("00000075-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-17-optimized.jpg", 0L },
                    { new Guid("00000076-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor1/floor1-18-optimized.jpg", 0L },
                    { new Guid("000000c9-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-1-optimized.jpg", 0L },
                    { new Guid("000000ca-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-2-optimized.jpg", 0L },
                    { new Guid("000000cb-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-3-optimized.jpg", 0L },
                    { new Guid("000000cc-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-4-optimized.jpg", 0L },
                    { new Guid("000000cd-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-5-optimized.jpg", 0L },
                    { new Guid("000000ce-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-6-optimized.jpg", 0L },
                    { new Guid("000000cf-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-7-optimized.jpg", 0L },
                    { new Guid("000000d0-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-8-optimized.jpg", 0L },
                    { new Guid("000000d1-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-9-optimized.jpg", 0L },
                    { new Guid("000000d2-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-10-optimized.jpg", 0L },
                    { new Guid("000000d3-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-11-optimized.jpg", 0L },
                    { new Guid("000000d4-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-12-optimized.jpg", 0L },
                    { new Guid("000000d5-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-13-optimized.jpg", 0L },
                    { new Guid("000000d6-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-14-optimized.jpg", 0L },
                    { new Guid("000000d7-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-15-optimized.jpg", 0L },
                    { new Guid("000000d8-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-16-optimized.jpg", 0L },
                    { new Guid("000000d9-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-17-optimized.jpg", 0L },
                    { new Guid("000000da-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-18-optimized.jpg", 0L },
                    { new Guid("000000db-0000-7000-8000-000000000000"), new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev/images/floor2/floor2-19-optimized.jpg", 0L }
                });

            migrationBuilder.InsertData(
                table: "site_sections",
                columns: new[] { "key", "media_ids", "updated_at", "version" },
                values: new object[,]
                {
                    { 1, new List<Guid> { new Guid("00000003-0000-7000-8000-000000000000"), new Guid("00000002-0000-7000-8000-000000000000"), new Guid("00000001-0000-7000-8000-000000000000") }, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 2, new List<Guid> { new Guid("00000004-0000-7000-8000-000000000000") }, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 3, new List<Guid> { new Guid("00000064-0000-7000-8000-000000000000"), new Guid("00000065-0000-7000-8000-000000000000"), new Guid("00000066-0000-7000-8000-000000000000"), new Guid("00000067-0000-7000-8000-000000000000"), new Guid("00000068-0000-7000-8000-000000000000"), new Guid("00000069-0000-7000-8000-000000000000"), new Guid("0000006a-0000-7000-8000-000000000000"), new Guid("0000006b-0000-7000-8000-000000000000"), new Guid("0000006c-0000-7000-8000-000000000000"), new Guid("0000006d-0000-7000-8000-000000000000"), new Guid("0000006e-0000-7000-8000-000000000000"), new Guid("0000006f-0000-7000-8000-000000000000"), new Guid("00000070-0000-7000-8000-000000000000"), new Guid("00000071-0000-7000-8000-000000000000"), new Guid("00000073-0000-7000-8000-000000000000"), new Guid("00000074-0000-7000-8000-000000000000"), new Guid("00000075-0000-7000-8000-000000000000"), new Guid("00000076-0000-7000-8000-000000000000") }, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 4, new List<Guid> { new Guid("000000c9-0000-7000-8000-000000000000"), new Guid("000000ca-0000-7000-8000-000000000000"), new Guid("000000cb-0000-7000-8000-000000000000"), new Guid("000000cc-0000-7000-8000-000000000000"), new Guid("000000cd-0000-7000-8000-000000000000"), new Guid("000000ce-0000-7000-8000-000000000000"), new Guid("000000cf-0000-7000-8000-000000000000"), new Guid("000000d0-0000-7000-8000-000000000000"), new Guid("000000d1-0000-7000-8000-000000000000"), new Guid("000000d2-0000-7000-8000-000000000000"), new Guid("000000d3-0000-7000-8000-000000000000"), new Guid("000000d4-0000-7000-8000-000000000000"), new Guid("000000d5-0000-7000-8000-000000000000"), new Guid("000000d6-0000-7000-8000-000000000000"), new Guid("000000d7-0000-7000-8000-000000000000"), new Guid("000000d8-0000-7000-8000-000000000000"), new Guid("000000d9-0000-7000-8000-000000000000"), new Guid("000000da-0000-7000-8000-000000000000"), new Guid("000000db-0000-7000-8000-000000000000") }, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 5, new List<Guid> { new Guid("00000001-0000-7000-8000-000000000000") }, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 },
                    { 6, new List<Guid> { new Guid("00000001-0000-7000-8000-000000000000") }, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 }
                });

            migrationBuilder.CreateIndex(
                name: "ux_admin_sessions_token_hash",
                table: "admin_sessions",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_site_section_revisions_section_at",
                table: "site_section_revisions",
                columns: new[] { "section_key", "replaced_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admin_accounts");

            migrationBuilder.DropTable(
                name: "admin_sessions");

            migrationBuilder.DropTable(
                name: "media_assets");

            migrationBuilder.DropTable(
                name: "site_section_revisions");

            migrationBuilder.DropTable(
                name: "site_sections");
        }
    }
}
