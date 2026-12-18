using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FinNex.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class YemekVeYolMaasNovleri : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "MaasNovleri",
                columns: new[]
                {
                    "Id",
                    "Ad",
                    "Aktivdir",
                    "DsmfyeCelb",
                    "GelirVergisiAzadMebleg",
                    "GuzestHeddineDaxil",
                    "IssizliyeCelb",
                    "ItsseCelb",
                    "ManualGelir",
                    "MezuniyyetOrtalamasinaDaxil",
                    "ProvodkaHesabAcari",
                    "SilenIcraciId",
                    "Silinib",
                    "SilinmeTarixi",
                    "Tip",
                    "VergiyeCelb",
                    "YaradanIcraciId",
                    "YaradilmaTarixi",
                    "YenilenmeTarixi",
                    "YenileyenIcraciId"
                },
                values: new object[,]
                {
                    { 24, "Yemək xərci (azad)", true, false, 0m, true, false, false, false, false, null, null, false, null, 1, false, null, new DateTime(2026, 1, 1), null, null },

                    { 25, "Yemək xərci (vergili)", true, true, 0m, true, false, false, false, true, null, null, false, null, 1, true, null, new DateTime(2026, 1, 1), null, null },

                    { 26, "Yol xərci", true, true, 0m, true, false, false, false, true, null, null, false, null, 1, true, null, new DateTime(2026, 1, 1), null, null }
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MaasNovleri",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "MaasNovleri",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "MaasNovleri",
                keyColumn: "Id",
                keyValue: 26);
        }
    }
}
