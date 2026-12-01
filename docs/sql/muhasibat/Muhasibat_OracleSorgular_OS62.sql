/* ============================================================================
   ÖS-6.2 — STATİSTİK VAHİDİN MÜŞTƏRİ HESABLARINDAN KÖÇÜRMƏLƏR VƏ DAXİLOLMALAR
   HAQQINDA STATİSTİK HESABAT (AMB "Ödəniş Statistikası" Əlavə 6.2)
   | Mühasibat — OracleSorgular INSERT/UPDATE (SQL Server-də işlət, Oracle-da YOX).
   Script TƏKRAR İŞLƏDİLƏ BİLƏR — artıq mövcud sətirləri YENİLƏYİR (IF EXISTS...UPDATE),
   yoxdursa yaradır.

   Mənbə: `odb.arh_dd` (statistik vahidin aylıq xam əməliyyat jurnalı) — mühasibin real
   "Hesabat" (Oktyabr 2026) vərəqi ilə Section B-dən MM-ə qədər (bax
   docs/sql/muhasibat/98_Os62_Diaqnostika.sql) addım-addım, canlı Oracle sorğuları ilə
   tutuşdurularaq TAM təsdiqlənmiş populyasiya qaydaları:

   ---------------------------------------------------------------------------
   KÖÇÜRMƏ (göndərilən) — Section Z-də MÜHASİB TƏRƏFİNDƏN TƏSDİQLƏNİB
   ("yoxladim, X-Z duzdur"):
     - Populyasiya: OTVET_ISPOLN=0, DEBET sinfi 38/39/40/41 (və ya debet 5-rəqəmli
       prefiksi 45011/45023 — FİZİKİ-nin istisna hesabları), KREDIT 5-rəqəmli prefiksi
       11010 (ÖLKƏDAXİLİ) / 15025, 35025, 15020 (ÖLKƏXARİCİ) ilə MƏHDUDDUR.
     - Şəxs statusu: DEBET sinfi 41 (və ya debet prefiksi 45011/45023) → FİZİKİ;
       DEBET sinfi 38/39/40 → HÜQUQİ.
     - Kanal: NOMER_PACHKI=999 → İnternet bankçılıq; əks halda (null daxil) → Kağız
       daşıyıcı.
     - "Hesablar arası" (debet=40060000001690100001 kimi) sətirlər İSTİSNA EDİLMİR —
       cəmə DAXİLDİR (mühasib: "beli,0999 ve sene atdigim sert" = bəli, [IB bayrağı] VƏ
       [göndərdiyim şərt hər ikisi doğrudur]).
     - "Bankdaxili" bu filtr altında RİYAZİ OLARAQ MÜMKÜN DEYİL (KREDIT whitelist-i
       hər sətri ÖLKƏDAXİLİ/ÖLKƏXARİCİ-yə məcbur edir) — qəsdən belədir, Köçürmə
       bölməsinin öz "Bankdaxili" sətri bu hesabatda YOXDUR.

   ---------------------------------------------------------------------------
   DAXİLOLMA (qəbul edilən) — Section MM-də HƏR İKİ fərziyyə canlı sınanıb TƏSDİQLƏNİB
   ("HƏR İKİ TEST CANLI SINANDI: İKİ FƏRZİYYƏ DƏ TƏSDİQLƏNDİ"):
     - Populyasiya: OTVET_ISPOLN filtri YOXDUR. KREDIT sinfi 38/39/40/41 ilə MƏHDUDDUR.
       DEBET 5-rəqəmli prefiksi 86220 (texniki/accrual yazılış — mühasibin raw "Daxil-
       olmalar" vərəqində HEÇ YOXDUR, Section MM-də Ctrl+F ilə birbaşa Excel-də
       yoxlanıldı) İSTİSNA EDİLİR.
     - Şəxs statusu: KREDIT sinfi 41 → FİZİKİ; KREDIT sinfi 38/39/40 → HÜQUQİ.
     - Mənşə (mensei): DEBET sinfi 11, VƏ YA (DEBET prefiksi 25019 VƏ KREDIT sinfi 41 —
       bu istisna YALNIZ FİZİKİ üçün doğrudur, Section LL/MM-də canlı sınanıb
       təsdiqlənib: FİZİKİ tərəfdə 25019-lu 121 sətir var, bunlar FİZİKİ-nin "Ölkədaxili"
       cəminə DAXİLDİR; HÜQUQİ tərəfdə isə 25019-lu TƏK bir sətir (365,00 ₼) səhvən
       Ölkədaxili sayılırdı, Excel-ə görə Bankdaxili olmalıdır) → BANKDANKƏNAR-
       ÖLKƏDAXİLİ; DEBET sinfi 15/35, VƏ YA debet prefiksi 35025/45023/45089 →
       BANKDANKƏNAR-ÖLKƏXARİCİ; əks halda → BANKDAXİLİ.
     - Kanal bölgüsü YOXDUR (NOMER_PACHKI bu bölmədə işlənmir).

   Hər iki sorğu YALNIZ XAM SƏTİRLƏRİ (debet/kredit/məbləğ/+köçürmədə nomer_pachki)
   qaytarır — klassifikasiya (sexs_statusu/kateqoriya/kanal) C#-da, `MuhasibatService.
   Os62Async`-də, ÖS-6.1-in `Os61Async`-ının eyni "raw-fetch + adlı predikat" naxışı ilə
   aparılır.

   {D1} / {D2} — servis tərəfindən dd-MM-yyyy formatında əvəz edilir (dövrün 1-ci
   günü / son günü).

   ⚠️ YALNIZ-OXU — Oracle-a heç nə yazılmır (SELECT, CLAUDE.md-nin "Oracle Verilənlər
   Bazası" qaydasına uyğun).
   ========================================================================== */

SET NOCOUNT ON;
BEGIN TRY
BEGIN TRAN;

DECLARE @DepId INT;

SELECT TOP 1 @DepId = Id
FROM   Departamentler
WHERE  (Ad LIKE N'%ühasib%' OR Ad LIKE N'%aliyy%')
  AND  ISNULL(Silinib,0) = 0
ORDER BY Id;

IF @DepId IS NULL
BEGIN
    INSERT INTO Departamentler (Ad, Aciqlama, YaradilmaTarixi, Silinib)
    VALUES (N'Mühasibatlıq', N'Maliyyə / mühasibat hesabatları', GETDATE(), 0);
    SET @DepId = SCOPE_IDENTITY();
END

DECLARE @Ad1 NVARCHAR(200), @Mahiyyet1 NVARCHAR(MAX), @Sql1 NVARCHAR(MAX);
DECLARE @Ad2 NVARCHAR(200), @Mahiyyet2 NVARCHAR(MAX), @Sql2 NVARCHAR(MAX);

/* ---------------------------------------------------------------------- */
/* 1) KÖÇÜRMƏ — göndərilən əməliyyatların xam sətirləri                   */
/* ---------------------------------------------------------------------- */

SET @Ad1       = N'Muhasibat — OS6.2 Kocurme';
SET @Mahiyyet1 = N'ÖS-6.2 — göndərilən köçürmələrin xam sətirləri (debet/kredit/
məbləğ/paket №), Fiziki-Hüquqi × Ölkədaxili-Ölkəxarici + İB/Kağız kanal
klassifikasiyası üçün. Mühasib tərəfindən 2026-10 üçün canlı təsdiqlənib
(bax docs/sql/muhasibat/98_Os62_Diaqnostika.sql, Section Z).';

SET @Sql1 = N'
select t.debet, t.kredit, t.summa_v_nacval, t.nomer_pachki
  from odb.arh_dd t
 where t.otvet_ispoln = 0
   and t.date_oper between to_date(''{D1}'',''dd-mm-yyyy'') and to_date(''{D2}'',''dd-mm-yyyy'')
   and ( substr(t.debet,1,2) in (''38'',''39'',''40'',''41'') or substr(t.debet,1,5) in (''45011'',''45023'') )
   and substr(t.kredit,1,5) in (''11010'',''15025'',''35025'',''15020'')
';

IF EXISTS (SELECT 1 FROM OracleSorgular WHERE SorguAdi = @Ad1 AND ISNULL(Silinib,0) = 0)
    UPDATE OracleSorgular
       SET SorguMetni = @Sql1, Mahiyyet = @Mahiyyet1, Aktiv = 1, DepartamentId = @DepId
     WHERE SorguAdi = @Ad1 AND ISNULL(Silinib,0) = 0;
ELSE
    INSERT INTO OracleSorgular
           (SorguAdi, Mahiyyet, SorguMetni, Aktiv, Kataloq, DepartamentId, YaradilmaTarixi, Silinib)
    VALUES (@Ad1, @Mahiyyet1, @Sql1, 1, 0, @DepId, GETDATE(), 0);

/* ---------------------------------------------------------------------- */
/* 2) DAXİLOLMA — qəbul edilən əməliyyatların xam sətirləri                */
/* ---------------------------------------------------------------------- */

SET @Ad2       = N'Muhasibat — OS6.2 Daxilolma';
SET @Mahiyyet2 = N'ÖS-6.2 — qəbul edilən daxilolmaların xam sətirləri (debet/kredit/
məbləğ), Fiziki-Hüquqi × Bankdaxili-Ölkədaxili-Ölkəxarici klassifikasiyası üçün.
Mühasib tərəfindən 2026-10 üçün canlı təsdiqlənib (bax docs/sql/muhasibat/
98_Os62_Diaqnostika.sql, Section MM — hər iki düzəliş: 86220 texniki-hesab istisnası
VƏ 25019-un FİZİKİ-yə məxsus ÖLKƏDAXİLİ istisnası).';

SET @Sql2 = N'
select t.debet, t.kredit, t.summa_v_nacval
  from odb.arh_dd t
 where t.date_oper between to_date(''{D1}'',''dd-mm-yyyy'') and to_date(''{D2}'',''dd-mm-yyyy'')
   and substr(t.kredit,1,2) in (''38'',''39'',''40'',''41'')
   and substr(t.debet,1,5) <> ''86220''
';

IF EXISTS (SELECT 1 FROM OracleSorgular WHERE SorguAdi = @Ad2 AND ISNULL(Silinib,0) = 0)
    UPDATE OracleSorgular
       SET SorguMetni = @Sql2, Mahiyyet = @Mahiyyet2, Aktiv = 1, DepartamentId = @DepId
     WHERE SorguAdi = @Ad2 AND ISNULL(Silinib,0) = 0;
ELSE
    INSERT INTO OracleSorgular
           (SorguAdi, Mahiyyet, SorguMetni, Aktiv, Kataloq, DepartamentId, YaradilmaTarixi, Silinib)
    VALUES (@Ad2, @Mahiyyet2, @Sql2, 1, 0, @DepId, GETDATE(), 0);

COMMIT TRAN;
PRINT N'Muhasibat — OS6.2 Kocurme/Daxilolma sorğuları yazıldı/yeniləndi.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    THROW;
END CATCH
