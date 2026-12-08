// DataAccess/Migrations/20261207100000_Sikayet.cs
using System;
using FinNex.DataAccess.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinNex.DataAccess.Migrations
{
    /// <summary>
    /// "Şikayətlər" — banka unvanlanan (müştəri) şikayətləri. PID ilk baxışdan
    /// şöbəyə ünvanlayır, şöbə nəticəni qeyd edir (07.12.2026).
    ///
    /// ⚠️ `Tapshiriqlar.GelenMailId` üçün QƏSDƏN heç bir FK constraint
    /// YARADILMIR — `GelenMailler` cədvəli bu layihədə EF migration-la deyil,
    /// `Program.cs`-dəki idempotent `IF NOT EXISTS` SQL bloku ilə (startup-da)
    /// qurulur. `Update-Database` bu bloku keçmədən, birbaşa işlədilə bilər —
    /// o zaman `GelenMailler` hələ mövcud olmaz və FK constraint-li bir
    /// migration `Invalid object name 'GelenMailler'` ilə sınardı. Sütun sadə,
    /// constraint-siz `int?`-dir — əlaqə yalnız tətbiq (servis) səviyyəsində
    /// saxlanılır.
    ///
    /// Seed YOXDUR — hər iki cədvəl boş başlayır.
    ///
    /// ⚠️ `InsertData` İSTİFADƏ EDİLMİR (CLAUDE.md) — migration-lar əl ilə
    /// yazılır, `.Designer.cs` yoxdur.
    ///
    /// ⚠️ `Sikayetler`-in 4 FK-si (Tapshiriqlar, Isciler×2, Departament)
    /// İLK versiyada `SetNull` idi — SQL Server bunu «may cause cycles or
    /// multiple cascade paths» (Error 1785) ilə RƏDD ETDİ, `CREATE TABLE`
    /// bütöv sındı, cədvəl heç yaranmadı (08.12.2026, real hadisə —
    /// `Migrate()` tətbiq başlayanda sakitcə uğursuz oldu, yalnız
    /// `Logs\log-<tarix>.txt`-dəki `[Migration XƏTA]` sətri göstərdi).
    /// Dördü də `Restrict`-ə keçirildi — `SikayetSenedleri.YukleyenIsciId`
    /// elə BAŞDAN `Restrict` idi, həmin ehtiyat qalan dörd FK-yə də tətbiq
    /// edilməli idi. Qayda: eyni cədvəldə BİRDƏN ÇOX `SetNull`/`Cascade`
    /// FK-si olanda (xüsusən eyni valideyn cədvələ 2+ yol gedirsə — burada
    /// Isciler-ə Tapshiriqlar ÜZƏRİNDƏN DƏ, Sikayetler ÜZƏRİNDƏN DƏ) SQL
    /// Server-in bu məhdudiyyətinə düşmə riski var.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261207100000_Sikayet")]
    public partial class Sikayet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Sikayetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MusteriAdSoyad = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MusteriTelefon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MusteriEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MusteriUnvan = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Metn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Kanali = table.Column<int>(type: "int", nullable: false),
                    DaxilOlmaTarixi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TapshiriqId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    TeyinEdenIsciId = table.Column<int>(type: "int", nullable: true),
                    TeyinTarixi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepartamentId = table.Column<int>(type: "int", nullable: true),
                    TeyinQeyd = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NeticeYazanIsciId = table.Column<int>(type: "int", nullable: true),
                    NeticeTarixi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Netice = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    YaradilmaTarixi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    YaradanIcraciId = table.Column<int>(type: "int", nullable: true),
                    YenileyenIcraciId = table.Column<int>(type: "int", nullable: true),
                    SilenIcraciId = table.Column<int>(type: "int", nullable: true),
                    YenilenmeTarixi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Silinib = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SilinmeTarixi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sikayetler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sikayetler_Tapshiriqlar_TapshiriqId",
                        column: x => x.TapshiriqId,
                        principalTable: "Tapshiriqlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sikayetler_Isciler_TeyinEdenIsciId",
                        column: x => x.TeyinEdenIsciId,
                        principalTable: "Isciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sikayetler_Isciler_NeticeYazanIsciId",
                        column: x => x.NeticeYazanIsciId,
                        principalTable: "Isciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sikayetler_Departament_DepartamentId",
                        column: x => x.DepartamentId,
                        principalTable: "Departament",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SikayetSenedleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SikayetId = table.Column<int>(type: "int", nullable: false),
                    FaylAdi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    FaylYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    YukleyenIsciId = table.Column<int>(type: "int", nullable: false),
                    YaradilmaTarixi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    YaradanIcraciId = table.Column<int>(type: "int", nullable: true),
                    YenileyenIcraciId = table.Column<int>(type: "int", nullable: true),
                    SilenIcraciId = table.Column<int>(type: "int", nullable: true),
                    YenilenmeTarixi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Silinib = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SilinmeTarixi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SikayetSenedleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SikayetSenedleri_Sikayetler_SikayetId",
                        column: x => x.SikayetId,
                        principalTable: "Sikayetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SikayetSenedleri_Isciler_YukleyenIsciId",
                        column: x => x.YukleyenIsciId,
                        principalTable: "Isciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddColumn<int>(
                name: "GelenMailId",
                table: "Tapshiriqlar",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sikayetler_TapshiriqId",
                table: "Sikayetler",
                column: "TapshiriqId");

            migrationBuilder.CreateIndex(
                name: "IX_Sikayetler_TeyinEdenIsciId",
                table: "Sikayetler",
                column: "TeyinEdenIsciId");

            migrationBuilder.CreateIndex(
                name: "IX_Sikayetler_NeticeYazanIsciId",
                table: "Sikayetler",
                column: "NeticeYazanIsciId");

            migrationBuilder.CreateIndex(
                name: "IX_Sikayetler_DepartamentId",
                table: "Sikayetler",
                column: "DepartamentId");

            migrationBuilder.CreateIndex(
                name: "IX_SikayetSenedleri_SikayetId",
                table: "SikayetSenedleri",
                column: "SikayetId");

            migrationBuilder.CreateIndex(
                name: "IX_SikayetSenedleri_YukleyenIsciId",
                table: "SikayetSenedleri",
                column: "YukleyenIsciId");

            migrationBuilder.CreateIndex(
                name: "IX_Tapshiriqlar_GelenMailId",
                table: "Tapshiriqlar",
                column: "GelenMailId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_Tapshiriqlar_GelenMailId", table: "Tapshiriqlar");
            migrationBuilder.DropColumn(name: "GelenMailId", table: "Tapshiriqlar");
            migrationBuilder.DropTable(name: "SikayetSenedleri");
            migrationBuilder.DropTable(name: "Sikayetler");
        }
    }
}