/* =====================================================================
   İşçi Id=25 — 2026-cı il, 11-ci ay (Noyabr) maaşının düzəlişi.
   Maas.Id=1301, Status=3 (Ödənilib) — status DƏYİŞDİRİLMİR.

   SƏBƏB: "IH-07 Əlavə Təminat" sətri 3.745,00 ƏVƏZİNƏ 5.127,53 olmalı idi.
   Bu, YALNIZ bir sətri (IH-07) dəyişmir — Brüt artdığı üçün vergi/DSMF/
   İşsizlik/İTSS (həm işçi, həm işəgötürən tərəfi) da YENİDƏN hesablanıb,
   çünki hamısı Brüt-ə bağlıdır. Rəqəmlər MaasHesablamaService-in real
   pilləli düsturu ilə ƏL İLƏ yoxlanıb (aşağıda EL İLƏ HESABLAMA bölməsi)
   və Net=7.299,58 DƏQIQ üst-üstə düşdü — bu, düsturun düzgün tutulduğunun
   sübutudur.

   ƏL İLƏ HESABLAMA (yoxlama üçün, DB-yə yazılmır):
     Yeni Brüt = 3.976,57 (Əsas) + 5.127,53 (IH-07) = 9.104,10
     Gəlir Vergisi    = 625,00 + (9104,10-8000)   × 14%  = 779,57
     DSMF İşçi        =   6,00 + (9104,10-200)    × 10%  = 896,41
     İşsizlik İşçi    = 9104,10 × 0,5%                    =  45,52
     İTSS İşçi        =  50,00 + (9104,10-2500)   × 0,5% =  83,02
     Net = 9104,10 − (779,57+896,41+45,52+83,02) = 7.299,58  ✓ TƏSDİQLƏNDİ
     DSMF İşəgötürən  = 1214,00 + (9104,10-8000)  × 11%  = 1.335,45
     İşsizlik İşəgötürən = 9104,10 × 0,5%                 =  45,52
     İTSS İşəgötürən  =  50,00 + (9104,10-2500)   × 0,5% =  83,02

   ⚠️ Əsas Əməkhaqqı sətrinin ÖZÜ dəyişmir (3.976,57 olaraq qalır) —
   yalnız IH-07 + 6 vergi/DSMF/İşsizlik/İTSS sətri + Maaslar.Brut/Net.

   İSTİFADƏ QAYDASI:
   0) ADDIM 0-ı işlət — bu gün üçün sətirlərin HƏLƏ yuxarıdaki köhnə
      (3.745,00-ə uyğun) rəqəmləri daşıdığını təsdiqlə.
   1) ADDIM 1-i (yalnız SELECT) işlət, "ƏVVƏL" sətirlərini gör.
   2) Rəqəmlər düzgündürsə ADDIM 2-ni (UPDATE, tranzaksiyalı) işlət —
      hər UPDATE-dən sonra DƏQIQ 1 sətir dəyişməlidir, əks halda skript
      özü ROLLBACK edib XƏTA atır (aşağıda izah olunub).
   3) ADDIM 3 (son SELECT) ilə "SONRA" bütün 8 sətiri yoxla.
   ===================================================================== */

DECLARE @MaasId     INT = 1301;
DECLARE @IsciId     INT = 25;
DECLARE @Il         INT = 2026;
DECLARE @Ay         INT = 11;

-- IH-07-in yeni dəyəri və ondan irəli gələn Brüt/Net
DECLARE @YeniIH07   DECIMAL(18,2) = 5127.53;   -- köhnə: 3745.00
DECLARE @YeniBrut   DECIMAL(18,2) = 9104.10;   -- 3976.57 (Əsas) + 5127.53
DECLARE @YeniNet    DECIMAL(18,2) = 7299.58;

-- Yeni vergi/DSMF/İşsizlik/İTSS dəyərləri (yuxarıdaki "ƏL İLƏ HESABLAMA")
DECLARE @YeniGelirVergisi      DECIMAL(18,2) = 779.57;
DECLARE @YeniDsmfIsci          DECIMAL(18,2) = 896.41;
DECLARE @YeniIssizlikIsci      DECIMAL(18,2) = 45.52;
DECLARE @YeniItssIsci          DECIMAL(18,2) = 83.02;
DECLARE @YeniDsmfIsegoturen    DECIMAL(18,2) = 1335.45;
DECLARE @YeniIssizlikIsegoturen DECIMAL(18,2) = 45.52;
DECLARE @YeniItssIsegoturen    DECIMAL(18,2) = 83.02;

DECLARE @Sebeb NVARCHAR(400) = N'IH-07 Əlavə Təminat 3.745,00-dən 5.127,53-ə düzəldildi (mühasib Excel-ində aşkar edilmiş səhv) — Brüt/vergi/DSMF/İşsizlik/İTSS (işçi+işəgötürən) buna uyğun yenidən hesablanıb, 30.11.2026';


/* =====================================================================
   ADDIM 0 — HAZIRKI VƏZİYYƏT (yalnız SELECT)
   ===================================================================== */

SELECT d.Id, d.MaasId, mn.Ad AS NovAdi, d.Mebleg, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId
ORDER BY d.Id;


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

-- 1b) IH-07 və 6 vergi/DSMF/İşsizlik/İTSS sətri — ƏVVƏL, köhnə dəyərlə yanaşı
SELECT
    d.Id, d.MaasId, mn.Ad AS NovAdi, d.Mebleg AS Kohne_Deyer,
    CASE
        WHEN mn.Ad LIKE N'%IH-07%'                                              THEN @YeniIH07
        WHEN mn.Ad LIKE N'%Gəlir Vergisi%'                                       THEN @YeniGelirVergisi
        WHEN mn.Ad LIKE N'%DSMF%' AND mn.Ad NOT LIKE N'%İşəgötürən%' AND mn.Ad NOT LIKE N'%İşv%' THEN @YeniDsmfIsci
        WHEN mn.Ad LIKE N'%DSMF%' AND (mn.Ad LIKE N'%İşəgötürən%' OR mn.Ad LIKE N'%İşv%')          THEN @YeniDsmfIsegoturen
        WHEN mn.Ad LIKE N'%İşsizlik%' AND mn.Ad NOT LIKE N'%İşəgötürən%' AND mn.Ad NOT LIKE N'%İşv%' THEN @YeniIssizlikIsci
        WHEN mn.Ad LIKE N'%İşsizlik%' AND (mn.Ad LIKE N'%İşəgötürən%' OR mn.Ad LIKE N'%İşv%')       THEN @YeniIssizlikIsegoturen
        WHEN mn.Ad LIKE N'%İTSS%' AND mn.Ad NOT LIKE N'%İşəgötürən%' AND mn.Ad NOT LIKE N'%İşv%'    THEN @YeniItssIsci
        WHEN mn.Ad LIKE N'%İTSS%' AND (mn.Ad LIKE N'%İşəgötürən%' OR mn.Ad LIKE N'%İşv%')           THEN @YeniItssIsegoturen
        ELSE NULL
    END AS Yeni_Deyer,
    d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId
ORDER BY d.Id;
-- ⚠️ "Yeni_Deyer" NULL çıxan sətir — bu 7 kateqoriyadan HEÇ BİRİNƏ uymayıb,
--    demək ADDIM 2-nin LIKE şərtləri bu bazadaki AD mətni ilə tam uyğun
--    gəlmir. ADDIM 2-ni işlətmədən ƏVVƏL bunu araşdır.


/* =====================================================================
   ADDIM 2 — DÜZƏLİŞ
   Hər UPDATE-dən SONRA @@ROWCOUNT yoxlanılır — DƏQIQ 1 sətir dəyişməlidir.
   Uyğun gəlməyən/tapılmayan/bir neçə sətrə düşən HƏR hal transaksiyanı
   ROLLBACK edib XƏTA ilə DAYANDIRIR (heç nə yazılmadan).
   ===================================================================== */

BEGIN TRAN;

-- 2a) IH-07 Əlavə Təminat
UPDATE d SET d.Mebleg = @YeniIH07,
    d.Aciqlama = CONCAT(ISNULL(d.Aciqlama, N''), N' | DÜZƏLİŞ (', CONVERT(varchar(16), GETDATE(), 120), N'): ', @Sebeb)
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%IH-07%';
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51000, N'IH-07 sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2b) Gəlir Vergisi
UPDATE d SET d.Mebleg = @YeniGelirVergisi
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%Gəlir Vergisi%';
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51001, N'Gəlir Vergisi sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2c) DSMF İşçi
UPDATE d SET d.Mebleg = @YeniDsmfIsci
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%DSMF%' AND mn.Ad NOT LIKE N'%İşəgötürən%' AND mn.Ad NOT LIKE N'%İşv%';
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51002, N'DSMF İşçi sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2d) DSMF İşəgötürən
UPDATE d SET d.Mebleg = @YeniDsmfIsegoturen
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%DSMF%' AND (mn.Ad LIKE N'%İşəgötürən%' OR mn.Ad LIKE N'%İşv%');
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51003, N'DSMF İşəgötürən sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2e) İşsizlik Sığortası İşçi
UPDATE d SET d.Mebleg = @YeniIssizlikIsci
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%İşsizlik%' AND mn.Ad NOT LIKE N'%İşəgötürən%' AND mn.Ad NOT LIKE N'%İşv%';
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51004, N'İşsizlik İşçi sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2f) İşsizlik Sığortası İşəgötürən
UPDATE d SET d.Mebleg = @YeniIssizlikIsegoturen
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%İşsizlik%' AND (mn.Ad LIKE N'%İşəgötürən%' OR mn.Ad LIKE N'%İşv%');
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51005, N'İşsizlik İşəgötürən sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2g) İTSS İşçi
UPDATE d SET d.Mebleg = @YeniItssIsci
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%İTSS%' AND mn.Ad NOT LIKE N'%İşəgötürən%' AND mn.Ad NOT LIKE N'%İşv%';
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51006, N'İTSS İşçi sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2h) İTSS İşəgötürən
UPDATE d SET d.Mebleg = @YeniItssIsegoturen
FROM MaasDetaylar d JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId AND mn.Ad LIKE N'%İTSS%' AND (mn.Ad LIKE N'%İşəgötürən%' OR mn.Ad LIKE N'%İşv%');
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51007, N'İTSS İşəgötürən sətri tapılmadı və ya bir neçə sətrə düşdü — dayandırıldı.', 1; END

-- 2i) Maaşın yekun Brüt/Net-i
UPDATE Maaslar SET BrutMebleg = @YeniBrut, NetMebleg = @YeniNet
WHERE Id = @MaasId AND IsciId = @IsciId AND Il = @Il AND Ay = @Ay;
IF @@ROWCOUNT <> 1 BEGIN ROLLBACK; THROW 51008, N'Maaslar sətri tapılmadı — dayandırıldı.', 1; END

-- 2j) "Əmək haqqı tarixçəsi" panelində görünsün deyə, HesablamaIzahi JSON-una
--     bir "melumati" sətir əlavə olunur (mövcud JSON-u SİLMİR, sona ƏLAVƏ edir).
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
-- Səhv gördünsə (COMMIT-dən ƏVVƏL), bunun əvəzinə ROLLBACK; işlət:
-- ROLLBACK;


/* =====================================================================
   ADDIM 3 — TƏSDİQ (SONRA)
   ===================================================================== */

SELECT Id, IsciId, Il, Ay, Status, BrutMebleg, NetMebleg, HesablamaIzahi
FROM Maaslar
WHERE Id = @MaasId;

SELECT d.Id, mn.Ad AS NovAdi, d.Mebleg AS Yeni_Deyer, d.Aciqlama
FROM MaasDetaylar d
JOIN MaasNovular mn ON mn.Id = d.MaasNovuId
WHERE d.MaasId = @MaasId
ORDER BY d.Id;
