using System;
using FinNex.DataAccess.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinNex.DataAccess.Migrations
{
    /// <summary>
    /// AI İstifadə Jurnalı (07.12.2026, istifadəçi tapşırığı) — hər bir real
    /// Anthropic API çağırışının qeydi (modul, qısa təsvir, model, token
    /// sayı, uğur/uğursuzluq). Admin → "AI İstifadə Jurnalı" siyahısının
    /// mənbəyidir.
    ///
    /// ⚠️ `InsertData` İŞLƏDİLMİR, `.Designer.cs` yoxdur (CLAUDE.md) — hər iki
    /// atribut sinfin ÖZÜNDƏDİR, Designer olmadığı üçün məcburidir.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261207090000_AiIstifadeJurnali")]
    public partial class AiIstifadeJurnali : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiIstifadeJurnalilari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Modul = table.Column<int>(type: "int", nullable: false),
                    Aciqlama = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    InputToken = table.Column<int>(type: "int", nullable: true),
                    OutputToken = table.Column<int>(type: "int", nullable: true),
                    Ugurlu = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    XetaMetni = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_AiIstifadeJurnalilari", x => x.Id);
                });

            // Admin siyahısının "Modul" filtri üçün.
            migrationBuilder.CreateIndex(
                name: "IX_AiIstifadeJurnalilari_Modul",
                table: "AiIstifadeJurnalilari",
                column: "Modul");

            // Admin siyahısının "İstifadəçi" filtri üçün.
            migrationBuilder.CreateIndex(
                name: "IX_AiIstifadeJurnalilari_YaradanIcraciId",
                table: "AiIstifadeJurnalilari",
                column: "YaradanIcraciId");

            // Admin siyahısının tarix aralığı filtri + default sıralama (ən son əvvəl) üçün.
            migrationBuilder.CreateIndex(
                name: "IX_AiIstifadeJurnalilari_YaradilmaTarixi",
                table: "AiIstifadeJurnalilari",
                column: "YaradilmaTarixi");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AiIstifadeJurnalilari");
        }
    }
}
