-- ========================================================================
-- ÖS-6.2 — "Statistik vahidin müştəri hesablarından köçürmələr və
-- daxilolmalar haqqında statistik hesabat" — İLK DİAQNOSTİKA (01.12.2026)
-- ========================================================================
-- Məqsəd: ÖS-6.2 (ÖS-6 vərəqinin 44-74-cü sətirləri, kodlar 1-26) HƏLƏ HEÇ
-- vaxt qurulmayıb — şablon faylındakı rəqəmlər statikdir, bizim kodumuz
-- ONLARI SƏSSİZ, dəyişmədən saxlayır (yalnız tam-ədədə yuvarlaqlaşdırır).
-- Bu fayl ONU qurmaq üçün BİRİNCİ addımdır — heç nə yazmır, YALNIZ-OXU.
--
-- ⚠️ ÖS-6.1-dən (`Muhasibat_OracleSorgular_OS6.sql`) FƏRQLİ olaraq, ÖS-6.2
-- HESAB-SNAPSHOT (bir anın vəziyyəti) deyil, ƏMƏLİYYAT (TRANSACTION) səviyyəli
-- bir hesabatdır — "bu AY ərzində aparılan köçürmələrin SAYI və HƏCMİ".
-- Mənbə ona görə `odb.licsch` (hesab siyahısı) DEYİL, `odb.arh_dd`
-- (əməliyyat arxivi, PID/AML modullarında artıq TƏSDİQLƏNMİŞ cədvəl) olmalıdır.
--
-- `otvet_ispoln = 0` → KÖÇÜRMƏ (transfer) işarəsidir — bu, TƏXMİN DEYİL,
-- `PID_OracleSorgular_GunlukKreditOdenisleri.sql`-də artıq sənədləşib:
--   "KÖÇÜRMƏ : otvet_ispoln = 0"
--
-- ⚠️ DİQQƏT — `odb.doc_dna_all_risk`/`doc_dna_all_tab` BURAYA YARAMAZ.
-- Bu cədvəllər GOAML-in "Risk" tabı üçün artıq RİSK-KRİTERİYALARINA GÖRƏ
-- SÜZÜLMÜŞ namizəd dəstidir (ölkə qara/boz siyahı, QHT və s.) — "bu ayın
-- BÜTÜN köçürmələri" demək DEYİL. ÖS-6.2 isə HƏR köçürməni saymalıdır.
-- Ona görə bu fayl `odb.arh_dd`-nin ÖZÜNDƏN başlayır.
--
-- Nəticələri PL/SQL Developer-də görüb BURAYA (yaxud mənə) qaytarın —
-- heç bir production kod bundan ƏVVƏL yazılmayacaq.
-- ========================================================================


-- =====================================================================
-- A) `odb.arh_dd`-nin TAM sütun siyahısı — kanal/mənbə sütunu axtarırıq
-- =====================================================================
-- `DOCUMENT_SOURCE`/`ID_VD` kimi bir sütun burada da varsa, GOAML-in
-- substring-uyğunluğu məntiqini (EXPRESS/EMANAT/ATM/POS/SWIFT və s.)
-- birbaşa köçürə bilərik — YOXDURSA, başqa bir mənbə axtarmalıyıq.
SELECT column_name, data_type, data_length
  FROM all_tab_columns
 WHERE owner = 'ODB' AND table_name = 'ARH_DD'
 ORDER BY column_id;


-- =====================================================================
-- B) Bir AYLIQ nümunə — cari hesabdan aparılan köçürmələr (ÖS-6.2 Sətir 1)
-- =====================================================================
-- Debet = cari hesab (Klass 38/39/40/41, Os61Async-in ARTIQ TƏSDİQLƏNMİŞ
-- CariFiziki/CariHuquqi məntiqi ilə EYNİ), otvet_ispoln=0 (köçürmə).
-- Tarixi özünüzün YOXLAYACAĞI aya uyğunlaşdırın (nümunədə Noyabr 2026).
SELECT t.recnum, t.date_oper, t.debet, t.kredit,
       t.summa_v_nacval, t.summa_v_inval, t.primechanie,
       SUBSTR(t.debet, 1, 2) debet_klass
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-11-2026', 'dd-mm-yyyy')
                        AND TO_DATE('30-11-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND ROWNUM <= 20
 ORDER BY t.date_oper;


-- =====================================================================
-- C) B-nin CƏMİ — ÖS-6.2 Sətir 1 (Cəmi) üçün namizəd rəqəm
-- =====================================================================
-- Bunu mühasibin Excel-indəki Sətir 1 (kod=1, "Cəmi") ilə TUTUŞDURUN.
-- Uyğun gəlsə, aşağıdaki fiziki/hüquqi bölgüsünə keçək; gəlməsə, bu
-- "köçürmə" tərifinin ÖZÜ (otvet_ispoln=0) və ya dövr aralığı SƏHVDİR.
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-11-2026', 'dd-mm-yyyy')
                        AND TO_DATE('30-11-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41');


-- =====================================================================
-- D) C-nin fiziki/hüquqi BÖLGÜSÜ (Sətir 1.1 / 1.2)
-- =====================================================================
-- Klass 41 = fiziki, Klass 38/39/40 = hüquqi — Os61Async-dəki
-- CariFiziki/CariHuquqi məntiqinin BİRƏ-BİR EYNİSİ.
SELECT
    SUM(CASE WHEN SUBSTR(t.debet,1,2) = '41' THEN 1 ELSE 0 END) fiziki_sayi,
    SUM(CASE WHEN SUBSTR(t.debet,1,2) = '41' THEN t.summa_v_nacval ELSE 0 END) fiziki_hecm,
    SUM(CASE WHEN SUBSTR(t.debet,1,2) IN ('38','39','40') THEN 1 ELSE 0 END) huquqi_sayi,
    SUM(CASE WHEN SUBSTR(t.debet,1,2) IN ('38','39','40') THEN t.summa_v_nacval ELSE 0 END) huquqi_hecm
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-11-2026', 'dd-mm-yyyy')
                        AND TO_DATE('30-11-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41');


-- =====================================================================
-- E) "Bankdaxili" vs "bankdankənar" — namizəd test
-- =====================================================================
-- Fərziyyə: KREDIT (alan tərəf) tərəfi DƏ bizim ÖZ balans hesablarımızın
-- (Klass 2x/3x/4x formatında, uzunluğu 20 simvol) formatındadırsa,
-- bu, BANKDAXİLİ (bizim öz müştərimizin başqa hesabına) köçürmədir.
-- Əks halda (uzunluq/format fərqlidir, məs. IBAN və ya korrespondent
-- hesab kodu) — BANKDANKƏNAR.
SELECT SUBSTR(t.debet,1,2) debet_klass,
       LENGTH(t.kredit) kredit_uzunluq,
       SUBSTR(t.kredit,1,2) kredit_klass,
       COUNT(*) sayi
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-11-2026', 'dd-mm-yyyy')
                        AND TO_DATE('30-11-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
 GROUP BY SUBSTR(t.debet,1,2), LENGTH(t.kredit), SUBSTR(t.kredit,1,2)
 ORDER BY sayi DESC;


-- =====================================================================
-- F) "Bankdankənar" köçürmələrin SWIFT/daxili-klirinq ilə əlaqəsi
-- =====================================================================
-- `doc_vnesh_swift`/`doc_vnesh_nacval`-ın RECNUM (və ya ID_VD) ilə
-- `odb.arh_dd`-yə BİRBAŞA (DOC_DNA_ALL_RISK-dən KEÇMƏDƏN) bağlana
-- bilib-bilmədiyini yoxlayır — mümkündürsə, SWIFT=ölkəxarici,
-- nacval=ölkədaxili bölgüsü üçün açar budur.
SELECT column_name, data_type FROM all_tab_columns
 WHERE owner='ODB' AND table_name IN ('DOC_VNESH_SWIFT','DOC_VNESH_NACVAL')
   AND column_name LIKE '%ID%' OR column_name LIKE '%RECNUM%' OR column_name LIKE '%DATE%'
 ORDER BY table_name, column_id;

-- Əgər yuxarıda RECNUM-a bənzər bir sütun çıxarsa, bunu sınayın:
-- SELECT COUNT(*) FROM odb.arh_dd t
--  JOIN odb.doc_vnesh_swift s ON s.recnum = t.recnum   -- (sütun adı fərqli ola bilər)
--  WHERE t.date_oper BETWEEN ... AND ...;


-- =====================================================================
-- G) Kanal (kağız daşıyıcı / internet / mobil / PC bankçılıq) — AÇIQ SUAL
-- =====================================================================
-- `primechanie` sahəsinin məzmununu (B bəndindəki nümunədən) nəzərdən
-- keçirin — "internet", "mobil", "ATM", "POS" kimi açar sözlər görünürsə,
-- GOAML-in substring-uyğunluğu məntiqi (TrnKanalTeyinEt) buraya da
-- adaptasiya oluna bilər. Görünmürsə, bu sahənin HARADAN gəldiyini
-- (başqa bir cədvəl, kanal kodu sütunu) TAPMAQ LAZIMDIR — uydurma
-- mənbə YAZILMAYACAQ.
SELECT DISTINCT t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-11-2026', 'dd-mm-yyyy')
                        AND TO_DATE('30-11-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND ROWNUM <= 50;
