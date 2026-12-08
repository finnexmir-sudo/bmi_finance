// DataAccess/Migrations/20261208090000_SikayetHedef.cs
using System;
using FinNex.DataAccess.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinNex.DataAccess.Migrations
{
    /// <summary>
    /// "Şikayət Hədəfləri" — PID bir şikayəti ünvanlayarkən şöbə-daxili KONKRET
    /// işçi(lər) seçə bilsin deyə (08.12.2026, istifadəçi tapşırığı). Bir
    /// `Sikayet`-in heç bir sətri YOXDURSA — bildiriş BÜTÜN şöbəyə gedir;
    /// sətirlər varsa YALNIZ həmin işçilərə. Yenidən ünvanlananda köhnə
    /// sətirlər yumşaq silinir, yeni seçimlə əvəzlənir
    /// (bax `SikayetService.HedefleriVeBildirisleriTetbiqEtAsync`).
    ///
    /// Seed YOXDUR — boş başlayır. `InsertData` İSTİFADƏ EDİLMİR (CLAUDE.md).
    ///
    /// ⚠️ `IsciId` FK-si QƏSDƏN `Restrict`-dir — eyni `Sikayetler`-in özü
    /// (20261207100000_Sikayet.cs) `Isciler`-ə gedən 2 FK-sini `SetNull`-dan
    /// `Restrict`-ə keçirməli olmuşdu (SQL Server Error 1785, «multiple
    /// cascade paths»). Burada riayət olunan ehtiyat EYNİDİR — `Sikayetler`
    /// FK-si (bu cədvəldə) `Cascade`-dir (şikayət silinəndə hədəf sətirləri
    /// də getsin, `SikayetSenedleri` ilə eyni qayda), AMMA `Isciler`-ə gedən
    /// YEGANƏ FK `Restrict` saxlanılıb ki, işçi silinməsi bu modulda
    /// gözlənilməz bir kaskad zənciri yaratmasın.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261208090000_SikayetHedef")]
    public partial class SikayetHedef : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SikayetHedefleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SikayetId = table.Column<int>(type: "int", nullable: false),
                    IsciId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_SikayetHedefleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SikayetHedefleri_Sikayetler_SikayetId",
                        column: x => x.SikayetId,
                        principalTable: "Sikayetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SikayetHedefleri_Isciler_IsciId",
                        column: x => x.IsciId,
                        principalTable: "Isciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SikayetHedefleri_SikayetId",
                table: "SikayetHedefleri",
                column: "SikayetId");

            migrationBuilder.CreateIndex(
                name: "IX_SikayetHedefleri_IsciId",
                table: "SikayetHedefleri",
                column: "IsciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SikayetHedefleri");
        }
    }
}
