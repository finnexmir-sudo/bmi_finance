using FinNex.DataAccess.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinNex.DataAccess.Migrations
{
    /// <summary>
    /// BMI Partner (bmibaku.az) inteqrasiyası — HTTPS pull.
    ///
    /// (1) `SistemAyarlari`-ya 3 konfiqurasiya sütunu: partnyorun API ünvanı,
    /// token-i, və sinxronun hardasa dayandığı "son id" kursoru.
    ///
    /// (2) YENİ, AYRI "giriş (intake)" cədvəli `BmiPartnerMuracietler`.
    ///
    /// ⚠️ 14.12.2026 DÜZƏLİŞİ — İLK versiya partnyor sahələrini BİRBAŞA
    /// `KreditMuracietler`-ə (9 sütun) əlavə edirdi. Bu, istifadəçinin əvvəlcə
    /// özü ilə razılaşdırdığı dizaynı pozurdu: partnyorun anonim saytından
    /// gələn, HƏLƏ yoxlanmamış müraciət məlumatı (uydurma ad, yanlış FİN, boş
    /// razılıq) komitə axınına (KreditMuraciet-in həqiqi iş yükü) birbaşa
    /// qarışmamalıdır — "Bir Kəmiyyətə İKİ/ÜÇ Yazıcı" bugunun eyni ailəsindən
    /// bir risk, AMMA əks istiqamətdə: gələcək HƏR `KreditMuraciet`
    /// istehlakçısının "bu sətir etibarlıdırmı?" sualını xatırlayıb
    /// filtrləməsinə güvənmək əvəzinə, etibarsız data STRUKTUR SƏVİYYƏSİNDƏ
    /// ayrı saxlanılır. Bu versiya o 9 sütunu LƏĞV EDİR (heç vaxt real mühitə
    /// çıxmayıb, data itkisi riski yoxdur), əvəzinə işçinin "Qəbul et" etdiyi
    /// anda real `KreditMuraciet` sətri yaradan AYRI bir giriş cədvəli qurur.
    ///
    /// Tək-tərəfli FK: `BmiPartnerMuracietler.KreditMuracietId` —
    /// `KreditMuracietler`-in özündə HEÇ BİR əks sütun YOXDUR (yalnız EF-in
    /// naviqasiya tərəfi, `AppDbContext`-dəki fluent konfiqurasiyaya bax) —
    /// eyni faktı İKİ sütunda saxlayıb sinxronizasiya riski yaratmamaq üçün.
    ///
    /// ⚠️ `Sikayetler` (07.12.2026) tərəfindən öyrənilmiş dərs: `Isciler`-ə
    /// gedən FK-lər `NO ACTION`-dır, `SET NULL`/`CASCADE` YOX — SQL Server
    /// eyni cədvəldə (və ya eyni valideyndə) birdən çox `SET NULL`/`CASCADE`
    /// FK-sini «may cause cycles or multiple cascade paths» (Error 1785) ilə
    /// rədd edir və `CREATE TABLE` bütöv sınır.
    ///
    /// Seed YOXDUR — cədvəl boş başlayır.
    ///
    /// ⚠️ `InsertData` İSTİFADƏ EDİLMİR (CLAUDE.md) — migration-lar əl ilə
    /// yazılır, `.Designer.cs` yoxdur.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261214090000_BmiPartnerKredit")]
    public partial class BmiPartnerKredit : Migration
    {
        protected override void Up(MigrationBuilder m)
        {
            // ── (1) SistemAyarlari — partnyor API konfiqurasiyası ─────────
            m.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                               WHERE TABLE_NAME  = 'SistemAyarlari'
                                 AND COLUMN_NAME = 'BmiPartnerApiUrl')
                BEGIN
                    ALTER TABLE [SistemAyarlari] ADD [BmiPartnerApiUrl] NVARCHAR(500) NOT NULL DEFAULT N'https://bmibaku.az/api';
                END

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                               WHERE TABLE_NAME  = 'SistemAyarlari'
                                 AND COLUMN_NAME = 'BmiPartnerApiToken')
                BEGIN
                    ALTER TABLE [SistemAyarlari] ADD [BmiPartnerApiToken] NVARCHAR(500) NOT NULL DEFAULT N'';
                END

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                               WHERE TABLE_NAME  = 'SistemAyarlari'
                                 AND COLUMN_NAME = 'BmiPartnerSonKreditId')
                BEGIN
                    ALTER TABLE [SistemAyarlari] ADD [BmiPartnerSonKreditId] BIGINT NOT NULL DEFAULT 0;
                END
            ");

            // ── (2) BmiPartnerMuracietler — giriş (intake) cədvəli ────────
            m.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES
                               WHERE TABLE_NAME = 'BmiPartnerMuracietler')
                BEGIN
                    CREATE TABLE [BmiPartnerMuracietler] (
                        [Id]                            INT IDENTITY(1,1) NOT NULL,
                        [Istinad]                       UNIQUEIDENTIFIER NOT NULL,
                        [PartnerId]                     NVARCHAR(100) NULL,
                        [AdSoyadAtaAdi]                 NVARCHAR(300) NOT NULL,
                        [FIN]                           NVARCHAR(20) NULL,
                        [KreditMeblegi]                 DECIMAL(18,2) NOT NULL,
                        [Valyuta]                       NVARCHAR(10) NOT NULL DEFAULT N'AZN',
                        [KreditMuddeti]                 NVARCHAR(50) NULL,
                        [IsYeri]                        NVARCHAR(300) NULL,
                        [EmekHaqqi]                     DECIMAL(18,2) NULL,
                        [Telefon]                       NVARCHAR(50) NULL,
                        [Meqsed]                        NVARCHAR(500) NULL,
                        [MehsulAdi]                     NVARCHAR(200) NULL,
                        [MehsulAcari]                   NVARCHAR(100) NULL,
                        [RaziliqKreditReyestri]         BIT NULL,
                        [RaziliqAsanFinans]             BIT NULL,
                        [RaziliqMelumatlarinDogrulugu]  BIT NULL,
                        [RaziliqTarixi]                 DATETIME2 NULL,
                        [RaziliqMetnVersiyasi]          NVARCHAR(50) NULL,
                        [MuracietTarixi]                DATETIME2 NOT NULL,
                        [PartnerTesdiqTarixi]           DATETIME2 NULL,
                        [Status]                        INT NOT NULL DEFAULT 0,
                        [BaxanIsciId]                   INT NULL,
                        [BaxilmaTarixi]                 DATETIME2 NULL,
                        [ReddSebebi]                    NVARCHAR(1000) NULL,
                        [KreditMuracietId]              INT NULL,
                        [YaradilmaTarixi]                DATETIME2 NOT NULL,
                        [YaradanIcraciId]                INT NULL,
                        [YenileyenIcraciId]              INT NULL,
                        [SilenIcraciId]                  INT NULL,
                        [YenilenmeTarixi]                DATETIME2 NULL,
                        [Silinib]                        BIT NOT NULL DEFAULT 0,
                        [SilinmeTarixi]                  DATETIME2 NULL,
                        CONSTRAINT [PK_BmiPartnerMuracietler] PRIMARY KEY CLUSTERED ([Id] ASC),
                        CONSTRAINT [FK_BmiPartnerMuracietler_Isciler_BaxanIsciId]
                            FOREIGN KEY ([BaxanIsciId]) REFERENCES [Isciler] ([Id]) ON DELETE NO ACTION,
                        CONSTRAINT [FK_BmiPartnerMuracietler_KreditMuracietler_KreditMuracietId]
                            FOREIGN KEY ([KreditMuracietId]) REFERENCES [KreditMuracietler] ([Id]) ON DELETE NO ACTION
                    );

                    CREATE UNIQUE INDEX [IX_BmiPartnerMuracietler_Istinad]
                        ON [BmiPartnerMuracietler] ([Istinad]);

                    CREATE INDEX [IX_BmiPartnerMuracietler_BaxanIsciId]
                        ON [BmiPartnerMuracietler] ([BaxanIsciId]);

                    -- Tək-tərəfli bir-bir əlaqə — bir KreditMuraciet sətri YALNIZ bir
                    -- BmiPartnerMuraciet-dən yarana bilər, ona görə UNİKAL.
                    CREATE UNIQUE INDEX [IX_BmiPartnerMuracietler_KreditMuracietId]
                        ON [BmiPartnerMuracietler] ([KreditMuracietId])
                        WHERE [KreditMuracietId] IS NOT NULL;
                END
            ");
        }

        protected override void Down(MigrationBuilder m)
        {
            m.Sql(@"
                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES
                           WHERE TABLE_NAME = 'BmiPartnerMuracietler')
                BEGIN
                    DROP TABLE [BmiPartnerMuracietler];
                END

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                           WHERE TABLE_NAME = 'SistemAyarlari' AND COLUMN_NAME = 'BmiPartnerSonKreditId')
                    ALTER TABLE [SistemAyarlari] DROP COLUMN [BmiPartnerSonKreditId];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                           WHERE TABLE_NAME = 'SistemAyarlari' AND COLUMN_NAME = 'BmiPartnerApiToken')
                    ALTER TABLE [SistemAyarlari] DROP COLUMN [BmiPartnerApiToken];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                           WHERE TABLE_NAME = 'SistemAyarlari' AND COLUMN_NAME = 'BmiPartnerApiUrl')
                    ALTER TABLE [SistemAyarlari] DROP COLUMN [BmiPartnerApiUrl];
            ");
        }
    }
}
