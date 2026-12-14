using FinNex.DataAccess.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinNex.DataAccess.Migrations
{
    /// <summary>
    /// BMI Partner (bmibaku.az) — confirm (tesdiq) ünvanı AYRI, TAM URL kimi.
    ///
    /// ⚠️ Kök səbəb (14.12.2026, lokal test ilə canlı tapıldı): kod
    /// `BmiPartnerSyncService`-də confirm ünvanını `{baza}/tesdiq` kimi
    /// HESABLAYIRDI (list ünvanının bazasından) — partnyorun sənədində
    /// isə BELƏ bir qayda YOXDUR, hər iki endpoint TAM, MÜSTƏQİL ünvan
    /// kimi verilib. Nəticə: `POST {baza}/tesdiq` HTTP 404 qaytarırdı,
    /// halbuki əsl yol `{baza}/kredit-muracietleri/tesdiq` imiş (log faylı
    /// ilə təsdiqləndi — GET list eyni bazada 200, POST tesdiq 404).
    ///
    /// Partnyorun öz məsləhəti: confirm ünvanını list ünvanından
    /// HESABLAMA, AYRI saxla — canlıya keçəndə yalnız iki sətir (bura +
    /// Admin panelindəki iki xana) dəyişəcək, yol fərziyyəsi bir daha
    /// kodda sərt yazılmayacaq.
    ///
    /// Yalnız YENİ bir sütun — mövcud `BmiPartnerApiUrl`/`BmiPartnerApiToken`/
    /// `BmiPartnerSonKreditId`-ə TOXUNULMUR.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261214120000_BmiPartnerTesdiqApiUrl")]
    public partial class BmiPartnerTesdiqApiUrl : Migration
    {
        protected override void Up(MigrationBuilder m)
        {
            m.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                               WHERE TABLE_NAME  = 'SistemAyarlari'
                                 AND COLUMN_NAME = 'BmiPartnerTesdiqApiUrl')
                BEGIN
                    ALTER TABLE [SistemAyarlari] ADD [BmiPartnerTesdiqApiUrl] NVARCHAR(500) NOT NULL
                        DEFAULT N'https://bmibaku.az/api/kredit-muracietleri/tesdiq';
                END
            ");
        }

        protected override void Down(MigrationBuilder m)
        {
            m.Sql(@"
                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                           WHERE TABLE_NAME = 'SistemAyarlari' AND COLUMN_NAME = 'BmiPartnerTesdiqApiUrl')
                    ALTER TABLE [SistemAyarlari] DROP COLUMN [BmiPartnerTesdiqApiUrl];
            ");
        }
    }
}
