using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QubaGarden.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_log",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unit_id = table.Column<int>(type: "integer", nullable: true),
                    actor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    details = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_log", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "calendar_blocks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<int>(type: "integer", nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false),
                    source_channel = table.Column<int>(type: "integer", nullable: true),
                    external_uid = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calendar_blocks", x => x.id);
                    table.CheckConstraint("ck_calendar_blocks_range_valid", "end_date > start_date");
                    table.CheckConstraint("ck_calendar_blocks_source_consistency", "(source = 1 AND source_channel IS NULL AND external_uid IS NULL)\nOR\n(source = 2 AND source_channel IS NOT NULL AND external_uid IS NOT NULL)");
                });

            migrationBuilder.CreateTable(
                name: "channel_listings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<int>(type: "integer", nullable: false),
                    unit_id = table.Column<int>(type: "integer", nullable: false),
                    external_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    import_url_encrypted = table.Column<string>(type: "text", nullable: true),
                    export_token_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    last_synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    consecutive_failures = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_channel_listings", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_action",
                table: "audit_log",
                column: "action");

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_occurred_at",
                table: "audit_log",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "ix_calendar_blocks_unit_range",
                table: "calendar_blocks",
                column: "unit_id")
                .Annotation("Npgsql:IndexInclude", new[] { "source", "source_channel" });

            migrationBuilder.CreateIndex(
                name: "ux_calendar_blocks_channel_uid",
                table: "calendar_blocks",
                columns: new[] { "source_channel", "external_uid" },
                unique: true,
                filter: "external_uid IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_channel_listings_channel_unit",
                table: "channel_listings",
                columns: new[] { "channel", "unit_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_channel_listings_export_token",
                table: "channel_listings",
                column: "export_token_hash",
                unique: true,
                filter: "export_token_hash IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_log");

            migrationBuilder.DropTable(
                name: "calendar_blocks");

            migrationBuilder.DropTable(
                name: "channel_listings");
        }
    }
}
