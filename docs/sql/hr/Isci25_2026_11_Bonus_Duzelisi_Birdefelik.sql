/* =====================================================================
   İşçi Id=25 — 2026-cı il, 11-ci ay (Noyabr) maaşının düzəlişi.
   Maas.Id=1301, Status=3 (Ödənilib) — status DƏYİŞDİRİLMİR, yalnız BİR
   gəlir sətri (MaasDetay) + Maaslar.BrutMebleg/NetMebleg düzəlir.

   ⚠️ HANSI SƏTİR DÜZƏLİR — ƏVVƏLCƏDƏN YAZILMAYIB. "Bonus/Mükafat" ola
   bilər, "IH-07 Əlavə Təminat" ola bilər, başqa bir gəlir növü ola bilər —
   ADDIM 0-ı işlədib 200.00-ni daşıyan HƏQİQİ sətri tapmadan DAVAM ETMƏ.

   İSTİFADƏ QAYDASI:
   0) ADDIM 0-ı işlət — 200.00 HANSI "NovAdi"-dədir, gör.
   1) @NovAdi-ni (aşağı, ADDIM 1-in başında) VƏ @YeniBonus/@YeniBrut/
      @YeniNet-i mühasibin Excel-dəki SON rəqəmləri ilə doldur.
   2) ADDIM 1-i (yalnız SELECT) işlət, "ƏVVƏL" sətrini gör — @NovAdi
      sətri həqiqətən 200.00 göstərirmi, təsdiqlə.
   3) Rəqəmlər düzgündürsə ADDIM 2-ni (UPDATE/INSERT) işlət.
   4) ADDIM 3 (son SELECT) ilə "SONRA" sətrini yoxla.
   ===================================================================== */

DECLARE @MaasId     INT = 1301;
DECLARE @IsciId     INT = 25;
DECLARE @Il         INT = 2026;
DECLARE @Ay         INT = 11;

-- ↓↓↓ BURANI DOLDUR — mühasibin Excel-indəki son, düzgün rəqəmlər ↓↓↓
DECLARE @YeniBonus  DECIMAL(18,2) = 500.00;   -- köhnə: 200.00
DECLARE @YeniBrut   DECIMAL(18,2) = 0.00;     -- Excel-dəki YEKUN Brüt
DECLARE @YeniNet    DECIMAL(18,2) = 0.00;     -- Excel-dəki YEKUN Net
DECLARE @Sebeb      NVARCHAR(400) = N'Bonus 200-dən 500-ə düzəldildi — mühasib Excel-ində aşkar edilmiş səhv, 30.11.2026';
-- ↑↑↑ BURANI DOLDUR ↑↑↑


/* =====================================================================
   ADDIM 0 — HANSI SƏTİR? (ƏVVƏLCƏ BUNU İŞLƏT)
   Maas.Id=1301-in BÜTÜN gəlir/tutulma sətirlərini göstərir — 200.00 AZN
   HANSI "NovAdi"-dədirsə (Bonus/Mükafat, IH-07 Əlavə Təminat, VM 98.2.1
   Gəlirləri, Hərbi Xidmət, Overtime...), @NovAdi-ni ONA görə doldur.
   ===================================================================== */

SELECT d.Id, d.MaasId, mn.Ad AS NovAdi, d.Mebleg, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId
ORDER BY d.Id;


/* =====================================================================
   ADDIM 1 — YOXLAMA (yalnız SELECT, heç nə yazmır)
   ===================================================================== */

-- ↓↓↓ ADDIM 0-ın nəticəsinə görə doldur — 200.00-ni daşıyan sətrin NovAdi-si ↓↓↓
DECLARE @NovAdi NVARCHAR(100) = N'Bonus/Mükafat';  -- məs: N'IH-07 Əlavə Təminat'
-- ↑↑↑

-- 1a) Maaşın özü — ƏVVƏL
SELECT
    m.Id, m.IsciId, m.Il, m.Ay, m.Status,
    m.BrutMebleg AS Kohne_Brut, @YeniBrut AS Yeni_Brut,
    m.NetMebleg  AS Kohne_Net,  @YeniNet  AS Yeni_Net
FROM Maaslar m
WHERE m.Id = @MaasId AND m.IsciId = @IsciId AND m.Il = @Il AND m.Ay = @Ay;

-- 1b) @NovAdi sətri (varsa) — ƏVVƏL
SELECT
    d.Id, d.MaasId, d.MaasNovuId, mn.Ad AS NovAdi,
    d.Mebleg AS Kohne_Deyer, @YeniBonus AS Yeni_Deyer, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad = @NovAdi;

-- 1c) @NovAdi üçün MaasNovuId (sətir yoxdursa, 2-ci addımda bu istifadə olunacaq)
SELECT Id AS NovMaasNovuId, Ad FROM MaasNovular WHERE Ad = @NovAdi;


/* =====================================================================
   ADDIM 2 — DÜZƏLİŞ (yalnız 1-ci addımı gördükdən, rəqəmləri
   təsdiqlədikdən sonra işlət)
   ===================================================================== */

BEGIN TRAN;

-- 2a) @NovAdi sətri varsa — üzərinə yaz
UPDATE d
SET d.Mebleg = @YeniBonus,
    d.Aciqlama = CONCAT(ISNULL(d.Aciqlama, N''), N' | DÜZƏLİŞ (', CONVERT(varchar(16), GETDATE(), 120), N'): ', @Sebeb)
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad = @NovAdi;

-- 2b) @NovAdi sətri YOXDURSA (əvvəlki dəyər 0 idi) — yeni sətir yarat
IF NOT EXISTS (
    SELECT 1 FROM MaasDetaylar d
    JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
    WHERE d.MaasId = @MaasId AND mn.Ad = @NovAdi
)
AND EXISTS (SELECT 1 FROM MaasNovular WHERE Ad = @NovAdi)
BEGIN
    INSERT INTO MaasDetaylar (MaasId, MaasNovuId, Mebleg, Aciqlama)
    SELECT @MaasId, Id, @YeniBonus,
           CONCAT(N'DÜZƏLİŞ (', CONVERT(varchar(16), GETDATE(), 120), N'): ', @Sebeb)
    FROM MaasNovular WHERE Ad = @NovAdi;
END

-- 2c) Maaşın yekun Brüt/Net-i — mühasibin Excel-dəki son rəqəmləri ilə əvəz olunur
UPDATE Maaslar
SET BrutMebleg = @YeniBrut,
    NetMebleg  = @YeniNet
WHERE Id = @MaasId AND IsciId = @IsciId AND Il = @Il AND Ay = @Ay;

-- 2d) "Əmək haqqı tarixçəsi" panelində görünsün deyə, HesablamaIzahi JSON-una
--     bir "melumati" sətir əlavə olunur (mövcud JSON-u SİLMİR, sona ƏLAVƏ edir).
--     Sənəd yazısı: Addim/Izah/Mebleg/Tip sahələri PascalCase-dir (kod bunu belə oxuyur).
UPDATE Maaslar
SET HesablamaIzahi = (
    SELECT JSON_MODIFY(
        ISNULL(HesablamaIzahi, N'[]'),
        'append $',
        JSON_QUERY((
            SELECT
                N'Əl ilə düzəliş (' + CONVERT(varchar(16), GETDATE(), 120) + N')' AS Addim,
                @Sebeb AS Izah,
                0 AS Mebleg,
                N'melumati' AS Tip
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        ))
    )
    FROM Maaslar WHERE Id = @MaasId
)
WHERE Id = @MaasId AND IsciId = @IsciId AND Il = @Il AND Ay = @Ay;

-- Hamısı düzgün görünürsə:
COMMIT;
-- Səhv gördünsə, COMMIT-i YOX, bunun əvəzinə ROLLBACK; işlət:
-- ROLLBACK;


/* =====================================================================
   ADDIM 3 — TƏSDİQ (SONRA)
   ===================================================================== */

SELECT Id, IsciId, Il, Ay, Status, BrutMebleg, NetMebleg, HesablamaIzahi
FROM Maaslar
WHERE Id = @MaasId;

SELECT d.Id, d.Mebleg AS Yeni_Deyer, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad = @NovAdi;
