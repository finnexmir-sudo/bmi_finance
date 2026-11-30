/* =====================================================================
   İşçi Id=25 — 2026-cı il, 11-ci ay (Noyabr) maaşının Bonus düzəlişi.
   Maas.Id=1301, Status=3 (Ödənilib) — status DƏYİŞDİRİLMİR, yalnız
   Bonus/Mükafat MaasDetay sətri + Maaslar.BrutMebleg/NetMebleg düzəlir.

   İSTİFADƏ QAYDASI:
   1) Aşağıdaki @YeniBonus / @YeniBrut / @YeniNet dəyərlərini mühasibin
      Excel-dəki SON (düzəldilmiş) rəqəmləri ilə əvəz et.
   2) ADDIM 1-i (yalnız SELECT) işlət, "ƏVVƏL" sətrini gör.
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
   ADDIM 1 — YOXLAMA (yalnız SELECT, heç nə yazmır)
   ===================================================================== */

-- 1a) Maaşın özü — ƏVVƏL
SELECT
    m.Id, m.IsciId, m.Il, m.Ay, m.Status,
    m.BrutMebleg AS Kohne_Brut, @YeniBrut AS Yeni_Brut,
    m.NetMebleg  AS Kohne_Net,  @YeniNet  AS Yeni_Net
FROM Maaslar m
WHERE m.Id = @MaasId AND m.IsciId = @IsciId AND m.Il = @Il AND m.Ay = @Ay;

-- 1b) Bonus/Mükafat sətri (varsa) — ƏVVƏL
SELECT
    d.Id, d.MaasId, d.MaasNovuId, mn.Ad AS NovAdi,
    d.Mebleg AS Kohne_Bonus, @YeniBonus AS Yeni_Bonus, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad = N'Bonus/Mükafat';

-- 1c) Bonus/Mükafat üçün MaasNovuId (sətir yoxdursa, 2-ci addımda bu istifadə olunacaq)
SELECT Id AS BonusMaasNovuId, Ad FROM MaasNovular WHERE Ad = N'Bonus/Mükafat';


/* =====================================================================
   ADDIM 2 — DÜZƏLİŞ (yalnız 1-ci addımı gördükdən, rəqəmləri
   təsdiqlədikdən sonra işlət)
   ===================================================================== */

BEGIN TRAN;

-- 2a) Bonus/Mükafat sətri varsa — üzərinə yaz
UPDATE d
SET d.Mebleg = @YeniBonus,
    d.Aciqlama = CONCAT(ISNULL(d.Aciqlama, N''), N' | DÜZƏLİŞ (', CONVERT(varchar(16), GETDATE(), 120), N'): ', @Sebeb)
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad = N'Bonus/Mükafat';

-- 2b) Bonus/Mükafat sətri YOXDURSA (əvvəlki bonus 0 idi) — yeni sətir yarat
IF NOT EXISTS (
    SELECT 1 FROM MaasDetaylar d
    JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
    WHERE d.MaasId = @MaasId AND mn.Ad = N'Bonus/Mükafat'
)
AND EXISTS (SELECT 1 FROM MaasNovular WHERE Ad = N'Bonus/Mükafat')
BEGIN
    INSERT INTO MaasDetaylar (MaasId, MaasNovuId, Mebleg, Aciqlama)
    SELECT @MaasId, Id, @YeniBonus,
           CONCAT(N'DÜZƏLİŞ (', CONVERT(varchar(16), GETDATE(), 120), N'): ', @Sebeb)
    FROM MaasNovular WHERE Ad = N'Bonus/Mükafat';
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

SELECT d.Id, d.Mebleg AS Bonus, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad = N'Bonus/Mükafat';
