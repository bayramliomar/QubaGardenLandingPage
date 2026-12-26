using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QubaGarden.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClosuresAndHouseRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "platform_closures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    listing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_closures", x => x.id);
                    table.CheckConstraint("ck_platform_closures_range_valid", "end_date > start_date");
                    table.ForeignKey(
                        name: "FK_platform_closures_channel_listings_listing_id",
                        column: x => x.listing_id,
                        principalTable: "channel_listings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "assistant_notes",
                keyColumn: "id",
                keyValue: 1,
                column: "notes",
                value: "Giriş saat 14:00-dan, çıxış 12:00-a qədər.\nGəliş ən geci 22:00-dadır, gələcəyiniz saatı əvvəlcədən yazın.\nŞənlik, ad günü məclisi və bu kimi tədbirlər keçirmək olmaz.\nHər yaşda uşaqla gəlmək olar. 7 yaşdan böyük uşaq böyük kimi sayılır.\nUşaq çarpayısı və əlavə yataq yoxdur.\nBir gecəlik qalmaq olur.\nEvə heyvan buraxılmır.\nEvin içində siqaret çəkmək olmaz, açıq havada olar.\nManqal, samovar və sac pulsuzdur.\nSəhər yeməyi ödənişlidir. Qiymətini ev sahibi WhatsApp-da deyir.\nTaksi xidməti ödənişlidir və əvvəlcədən deyilməlidir. Qiymətini ev sahibi WhatsApp-da deyir.\nSaytdan və ya WhatsApp-dan edilən rezervasiya üçün 50 AZN beh alınır. Qonaq rezervasiyanı ləğv etsə, beh qaytarılmır, çünki həmin günlər başqa qonağa verilmir.\nAirbnb, Booking.com və VRBO-dan edilən rezervasiyada ləğv qaydası həmin saytda yazılandır.");

            migrationBuilder.CreateIndex(
                name: "ix_platform_closures_listing",
                table: "platform_closures",
                column: "listing_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "platform_closures");

            migrationBuilder.UpdateData(
                table: "assistant_notes",
                keyColumn: "id",
                keyValue: 1,
                column: "notes",
                value: "");
        }
    }
}
