-- ========================================================================
-- ÖS-6.2 — "Statistik vahidin müştəri hesablarından köçürmələr və
-- daxilolmalar haqqında statistik hesabat" — HƏQİQİ FORMULA ƏSASINDA
-- DİAQNOSTİKA (01.12.2026, İKİNCİ VERSİYA — birinci versiya SİLİNİB,
-- ÇÜNKİ TƏXMİNƏ əsaslanırdı; bu versiya mühasibin ÖZ Excel faylındakı
-- CANLI FORMULALARDAN (OVS_yeni_6.2.xlsx, "Hesabat" vərəqi) çıxarılıb.
-- ========================================================================
--
-- Mühasibin öz iş prosesi (4 fayldan — OVS_yeni_6.2.xlsx, OS_old_2026.xls,
-- OS_yeni_2026.xlsm, OVS_yeni_6.1.xlsm — AŞKARLANDI, VBA makroları da
-- oxundu): hər ay BMI-nin ÖZ sistemindən (hansı — AÇIQ QALIR, aşağı bax)
-- iki XAM ixrac götürülür — "Köçürmələr" (bu aya aid göndərilən pul) və
-- "Daxilolmalar" (bu aya aid gələn pul) — başlıqsız, sütun hərflərinə görə
-- işlənən iki vərəq. Bunların ÜZƏRİNDƏ "_mod" adlı KÖMƏKÇİ vərəqlər hər
-- hesabın (Debet/Kredit) Klass (2 rəqəm) və Bölmə (5 rəqəm) hissələrini
-- `MID()` düsturu ilə AYIRIR, "Hesabat" vərəqi isə YALNIZ bu "_mod"
-- sütunlarına COUNTIFS/SUMIFS yazır.
--
-- NƏTİCƐ — klassifikasiya məntiqi TAM AŞKARLANDI (Excel-in ÖZÜNDƏN,
-- TƏXMİN DEYİL):
--   • Fiziki/Hüquqi: Klass 41=fiziki, 38/39/40=hüquqi — Os61Async-in
--     ARTIQ TƏSDİQLƏNMİŞ CariFiziki/CariHuquqi məntiqi İLƏ BİRƏ-BİR EYNİ.
--   • Sahibkar (hüquqi şəxs yaratmadan): Bölmə IN (41040,41045,41050,41055)
--     — Os61Async-in `sahibkarCariBolmeler` dəstinin EYNİSİ.
--   • Bankdaxili vs bankdankənar (ölkədaxili/ölkəxarici) — DİGƏR tərəfin
--     (kredit/debet) Klass-ına görə: ödənişin digər tərəfi DƏ bizim öz
--     müştəri klaslarımızdan (38/39/40/41/45) birindədirsə → BANKDAXİLİ;
--     digər tərəfin Klass-ı 11-dirsə → BANKDANKƏNAR, ÖLKƏDAXİLİ; 15 və ya
--     35-dirsə → BANKDANKƏNAR, ÖLKƏXARİCİ. Bəzi hallarda bu, SABİT, konkret
--     hesab nömrələri ilə DƏ yoxlanır (məs. kredit=45019000000000400000,
--     debet bölmə=45011/45023/35025/45089, Daxilolmalar-da debet bölmə=25019).
--   • Xarici valyuta: hesab nömrəsinin 7-8-ci simvolları (MID(hesab,7,2))
--     >0-dırsa, həmin tərəf XARİCİ VALYUTADADIR.
--   • Kağız daşıyıcı / internet bankçılıq (YALNIZ Köçürmələr üçün, YALNIZ
--     3-cü bölmə) — XAM "Köçürmələr" vərəqinin M sütununda bəzi sətirlərdə
--     (286 sətirdən CƏMİ 19-u) "999" (internet bankçılıq) və ya "0" dəyəri
--     var, QALAN sətirlərdə BOŞDUR. "Kağız daşıyıcı" = CƏMİ − (999 sayı).
--     Bu sütunun Oracle-dakı MƏNBƏYİ HƏLƏ TAPILMAYIB — aşağı H bəndinə bax.
--
-- AÇIQ QALAN, YALNIZ bu diaqnostika ilə HƏLL OLUNACAQ İKİ SUAL:
--   1) Xam "Köçürmələr"/"Daxilolmalar" ixracı Oracle-da HANSI cədvəl/
--      sorğudur? (DEBET/KREDIT sütunları 21 simvollu, baş tərəfdə boşluq
--      ilə — Oracle CHAR-pad formatı; TARİX, SƏNƏD №, MƏBLƏĞ, PRIMECHANIE
--      sahələri də var.)
--   2) "999/0" kanal bayrağı (yalnız 286 sətirdən 19-unda dolu, qalanı
--      BOŞ) haradan gəlir? `primechanie` mətnində heç bir "internet"/
--      "mobil" açar sözü YOXDUR — mətn-əsaslı (GOAML-dəki TrnKanalTeyinEt
--      kimi) uyğunlaşdırma BURAYA YARAMAZ, sətirlər TEXNİKİ cəhətdən
--      işarələnib.
--
-- Nəticələri PL/SQL Developer-də görüb BURAYA (yaxud mənə) qaytarın —
-- heç bir production kod bundan ƏVVƏL yazılmayacaq.
-- ========================================================================


-- =====================================================================
-- A) `odb.arh_dd`-nin TAM sütun siyahısı — mənbə namizədi
-- =====================================================================
SELECT column_name, data_type, data_length
  FROM all_tab_columns
 WHERE owner = 'ODB' AND table_name = 'ARH_DD'
 ORDER BY column_id;


-- =====================================================================
-- B) Noyabr 2026, Klass 38/39/40/41-dən gedən köçürmə — namizəd nəticə
-- =====================================================================
-- Mühasibin faylı Oktyabr 2026 üçün idi (286 sətir) — bu sorğunu ƏVVƏLCƏ
-- EYNİ (Oktyabr 2026) ayla sınayın ki, mühasibin 286 sətri ilə TAM
-- tutuşdurula bilsin; sonra Noyabr üçün də işlədin.
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41');
-- Mühasibin "Hesabat" vərəqinin D6 (Kod 1, Cəmi) xanası ilə tutuşdurun —
-- bu, Oktyabr 2026 üçün COUNTIFS(Köçürmələr_mod!G:G,38..41) cəmidir.


-- =====================================================================
-- C) B-nin fiziki/hüquqi bölgüsü — Sətir 1.1 / 1.2
-- =====================================================================
SELECT
    SUM(CASE WHEN SUBSTR(t.debet,1,2) = '41' THEN 1 ELSE 0 END) fiziki_sayi,
    SUM(CASE WHEN SUBSTR(t.debet,1,2) = '41' THEN t.summa_v_nacval ELSE 0 END) fiziki_hecm,
    SUM(CASE WHEN SUBSTR(t.debet,1,2) IN ('38','39','40') THEN 1 ELSE 0 END) huquqi_sayi,
    SUM(CASE WHEN SUBSTR(t.debet,1,2) IN ('38','39','40') THEN t.summa_v_nacval ELSE 0 END) huquqi_hecm
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41');


-- =====================================================================
-- D) Bankdaxili/bankdankənar namizəd — kredit tərəfin Klass paylanması
-- =====================================================================
-- Mühasibin formulası "kredit klass"-a (MID(kredit,2,2)) baxır: 38-41/45
-- = bankdaxili, 11 = bankdankənar-ölkədaxili, 15/35 = bankdankənar-
-- ölkəxarici. Bu qrup-nəticəni (debet klass × kredit klass) mühasibin
-- Hesabat!D11/D16/D21 (Kod 2/3/4) rəqəmləri ilə tutuşdurun.
SELECT SUBSTR(t.debet,1,2) debet_klass,
       SUBSTR(t.kredit,1,2) kredit_klass,
       COUNT(*) sayi,
       SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
 GROUP BY SUBSTR(t.debet,1,2), SUBSTR(t.kredit,1,2)
 ORDER BY debet_klass, sayi DESC;


-- =====================================================================
-- E) Xarici valyuta namizədi — hesab nömrəsinin 7-8-ci simvolu
-- =====================================================================
SELECT SUBSTR(t.debet,1,2) debet_klass,
       SUBSTR(t.debet,7,2) debet_valyuta_kod,
       COUNT(*) sayi
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
 GROUP BY SUBSTR(t.debet,1,2), SUBSTR(t.debet,7,2)
 ORDER BY debet_klass, sayi DESC;


-- =====================================================================
-- F) "999" kanal bayrağı — DƏQIQ sənəd №-lərlə axtarış (Oktyabr 2026)
-- =====================================================================
-- Mühasibin xam "Köçürmələr" vərəqində "999" işarəli sətirlərin sənəd
-- nömrələri (C sütunu) bunlardır: 1789,1790,1792,1793,1794,1796,1797,
-- 1798,1799,1804,1805,1810,1813 (hamısı Oktyabr 2026, 05-22 arası).
-- "0" işarəli sətirlər isə FƏRQLİ formatda sənəd nömrələri daşıyır:
-- 26902507020AS, 26903054186AT (büdcə/vergi kodu formatı), "08", "01".
-- `odb.arh_dd`-də bu sənəd nömrələrinə uyğun gələn sütunu (RECNUM, yoxsa
-- başqa bir sahə — DOCNUM/NOMER və s.) TAPIN, sonra həmin sətirlərin BÜTÜN
-- sütunlarına baxın — "999" sətirləri ilə "0"/boş sətirlər arasında
-- (DEBET/KREDIT format, FİLİAL, əməliyyatın başqa bir sütunu) FƏRQ varmı?
SELECT *
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.summa_v_nacval IN (8150, 1500, 270, 4983.6, 5040, 1091.8, 1164.2,
                             4997.3, 7020, 5, 110, 64600, 14600)
 ORDER BY t.date_oper;
-- Bu 13 məbləğ "999" işarəli sətirlərin məbləğləridir (yuxarıdaki sənəd
-- nömrələrinə uyğun) — onları TAPMAQ, sonra `arh_dd`-nin HƏR sütununa
-- (`SELECT *`-in nəticəsində) baxıb "bu sətirləri DİGƏRLƍRİNDƏN ayıran
-- hansı sütundur?" sualına cavab axtarmaq lazımdır.


-- =====================================================================
-- G) F-in ƏKS NÜMUNƏSİ — "0" işarəli sətirlər (eyni sualın əksi)
-- =====================================================================
SELECT *
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.summa_v_nacval IN (0.05, 10, 4.28, 19.65, 2912.9, 3601.59)
 ORDER BY t.date_oper;


-- =====================================================================
-- H) Mümkün "kanal" sütunu — `arh_dd`-nin ÖZÜNDƏ belə bir sütun varmı?
-- =====================================================================
-- A bəndinin nəticəsinə görə sütun adlarına baxın — KANAL/CHANEL/CHANNEL/
-- ISTIFADECI/OPERATOR/TERMINAL/FILIAL kimi bir söz keçən sütun varsa,
-- F/G bəndlərindəki sətirlər üzərində onun dəyərini yoxlayın.
SELECT t.recnum, t.date_oper, t.debet, t.kredit, t.summa_v_nacval,
       t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper = TO_DATE('05-10-2026', 'dd-mm-yyyy')
   AND t.debet LIKE '4006%';
-- Bu, "Hesablar arasi" sənəd №1789-un (999 işarəli) öz sətridir — RECNUM-u
-- tapıb, sonra `all_source`/`v$sql` ilə (əvvəlki GOAML araşdırmalarında
-- artıq sınanmış üsul) bu RECNUM-a istinad edən BAŞQA bir Oracle sorğusu/
-- görünüş axtarmaq mümkündür, əgər A/F/G-dən HEÇ nə çıxmasa.


-- =====================================================================
-- I) 01.12.2026 — YENİ TAPINTI: DOCUMENT_SOURCE / VID_OPERACII sütunları
-- =====================================================================
-- `all_tab_columns` siyahısında iki ÇOX VACİB namizəd aşkar edildi:
-- DOCUMENT_SOURCE (VARCHAR2 400) — çox güman KANAL/MƏNBƏ sahəsidir
-- (internet bankçılıq / kağız daşıyıcı sualının CAVABI bura ola bilər).
-- VID_OPERACII (NUMBER) — "əməliyyatın növü" — çox güman REAL köçürməni
-- FX-reqlamentasiya/texniki yazılışlardan (bax aşağı J bəndi) AYIRAN sahədir.

-- I.1) DOCUMENT_SOURCE-un dəyər paylanması (Oktyabr 2026, köçürmə namizədi)
SELECT t.document_source, COUNT(*) sayi
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
 GROUP BY t.document_source
 ORDER BY sayi DESC;

-- I.2) VID_OPERACII-nin dəyər paylanması — HƏR DƏYƏR üçün nümunə primechanie
SELECT t.vid_operacii, COUNT(*) sayi,
       MIN(t.primechanie) KEEP (DENSE_RANK FIRST ORDER BY t.recnum) numune_1,
       MAX(t.primechanie) KEEP (DENSE_RANK FIRST ORDER BY t.recnum) numune_2
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
 GROUP BY t.vid_operacii
 ORDER BY sayi DESC;


-- =====================================================================
-- J) "Kurs fərqi" (FX-reqlamentasiya) sətirlərini XARİC EDİB YENİDƏN SAY
-- =====================================================================
-- Fərziyyə: 391 - 286 = 105 fərq, kredit klass=66/67-nin bir hissəsi
-- "Kurs fərqi" texniki yazılışdır (ekran-görüntüsündəki nümunə kimi),
-- real köçürmə DEYİL. Bu sorğu onları çıxarıb neçə qaldığını göstərir —
-- NƏTİCƏ 286-YA YAXINLAŞIRSA, bu, DOĞRU filtrdir.
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND NOT (t.primechanie LIKE 'Kurs f%');


-- =====================================================================
-- K) "999" sətirlərinin DOCUMENT_SOURCE/VID_OPERACII-si — F bəndinin davamı
-- =====================================================================
-- F bəndindəki 13 "999" işarəli məbləğin sətirlərinə indi DOCUMENT_SOURCE/
-- VID_OPERACII/OPCODE_2 sütunlarını da əlavə et — bu, kanal sualının
-- CAVABI ola bilər.
SELECT t.recnum, t.date_oper, t.debet, t.kredit, t.summa_v_nacval,
       t.vid_operacii, t.document_source, t.opcode_2, t.kds_1,
       t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.summa_v_nacval IN (8150, 1500, 270, 4983.6, 5040, 1091.8, 1164.2,
                             4997.3, 7020, 5, 110, 64600, 14600)
 ORDER BY t.date_oper;


-- =====================================================================
-- L) 13 "999" sənəd №-si ilə DƏQIQ uyğunluq — NOMER_DOCUM üzrə (F/K-dən
--    FƏRQLİ: F/K məbləğ üzrə axtarırdı, məbləğ UNİKAL DEYİL — K-nın 9-cu
--    sətri (document_source="(IPS)", "(IB)" OLMADAN) çox güman TƏSADÜFİ
--    məbləğ uyğunluğudur, HƏQİQİ "999" sətri DEYİL. Bu sorğu sənəd №-sinə
--    görə DƏQIQ eyniləşdirir.
-- =====================================================================
SELECT t.recnum, t.date_oper, t.nomer_docum, t.debet, t.kredit,
       t.summa_v_nacval, t.vid_operacii, t.document_source, t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.nomer_docum IN ('1789','1790','1792','1793','1794','1796','1797',
                          '1798','1799','1804','1805','1810','1813')
 ORDER BY t.nomer_docum;
-- GÖZLƏNİLƏN: 13 sətir, HAMISININ document_source-u "(IB)" DAŞIMALIDIR —
-- doğrulansa, kanal sualı BAĞLANIR: document_source LIKE '%(IB)%' →
-- internet bankçılıq, əks halda kağız daşıyıcı.


-- =====================================================================
-- M) VID_OPERACII IS NULL qrupu (152 sətir) — İÇİ QARIŞIQ ola bilər.
--    I.2-dəki "nümunə" sətri YALNIZ bir sətri göstərirdi (MIN/MAX eyni
--    sətrə düşüb — sorğu səhvi), YƏNİ 152 sətrin HAMISI "dövlət büdcəsinə
--    borc" OLMAYA BİLƏR. Kredit klass + mətn naxışına görə PARÇALA.
-- =====================================================================
SELECT SUBSTR(t.kredit,1,2) kredit_klass,
       CASE WHEN LOWER(t.primechanie) LIKE '%budce%'
             OR LOWER(t.primechanie) LIKE '%dovlet%' THEN 'DOVLET_BORCU'
            ELSE 'DIGER' END kateqoriya,
       COUNT(*) sayi,
       SUM(t.summa_v_nacval) hecm_azn,
       MIN(t.primechanie) KEEP (DENSE_RANK FIRST ORDER BY t.recnum) numune
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.vid_operacii IS NULL
 GROUP BY SUBSTR(t.kredit,1,2),
          CASE WHEN LOWER(t.primechanie) LIKE '%budce%'
                OR LOWER(t.primechanie) LIKE '%dovlet%' THEN 'DOVLET_BORCU'
               ELSE 'DIGER' END
 ORDER BY kredit_klass, sayi DESC;


-- =====================================================================
-- N) YENİDƏN SAY — Kurs fərqi (97) + kreditin faizi (96) + dövlət borcu
--    (mətn naxışı) ÜÇÜNÜ BİRLİKDƏ xaric edib 286-ya nə qədər yaxınlaşdığını
--    yoxla. J bəndi (yalnız Kurs fərqi xaric) 162 verdi — bu, 286-dan
--    AŞAĞI düşür (çox kəsilib), ona görə YALNIZ Kurs fərqi düzgün filtr
--    DEYİL; N-in nəticəsi bu üçünü birgə çıxaranda nə qalacağını göstərir.
-- =====================================================================
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND NVL(t.vid_operacii, -1) NOT IN (96, 97)
   AND NOT (LOWER(t.primechanie) LIKE '%budce%'
         OR LOWER(t.primechanie) LIKE '%dovlet%');


-- =====================================================================
-- NƏTİCƏLƏR (01.12.2026, L/M/N nəticələrindən sonra)
-- =====================================================================
-- L) ✅ TƏSDİQLƏNDİ — 13 sənəd №-nin (1789..1813) HAMISININ document_source-u
--    "(IB)" daşıyır (13/13). K bəndindəki 9-cu "false positive" sətir (yalnız
--    "(IPS)", "(IB)" yoxdu) HƏQİQİ "999" sətri DEYİLMİŞ — sadəcə eyni (5 AZN)
--    məbləğli, təsadüfi uyğun gələn BAŞQA bir əməliyyat idi.
--    ⇒ KANAL SUALI BAĞLANDI: document_source LIKE '%(IB)%' → internet
--      bankçılıq, əks halda → kağız daşıyıcı.
--
-- M) VID_OPERACII IS NULL (152 sətir) qrupu HETEROGEN çıxdı:
--      kredit klass 11, "dövlət büdcəsinə borc"  → 39 sətir,  9 315,97 ₼
--      kredit klass 11, "Hesablar arası" (digər) → 21 sətir, 129 967,25 ₼
--      kredit klass 67, "KÖÇÜRMƏ HAQQI" (komissiya) → 92 sətir, 203,44 ₼
--    Son qrup (92 sətir, orta ~2,2 ₼) AÇIQ-AŞKAR BANK KOMİSSİYASI sətirləridir
--    (hər köçürmənin ÖZÜ YOX, onun haqqının ayrıca sətri) — "köçürmə" SAYILMAMALIDIR.
--
-- N) Kurs fərqi(97) + kreditin faizi(96) + "dövlət borcu" ÜÇÜNÜ birgə xaric
--    etdikdə: 113 sətir, 130 170,69 ₼ — bu, 286-dan DAHA DA UZAQLAŞDI (əvvəlki
--    J=162-dən də AŞAĞI). Yəni "dövlət borcu"nu xaric etmək İSTİQAMƏT SƏHVİDİR —
--    deməli bu 39 sətir, görünür, HƏQİQƏTƏN "köçürmə" sayılmalıdır (mühasibin
--    sheet-i xəzinəyə/büdcəyə gedən ödənişi DƏ köçürmə kimi sayır).
--
-- ⚠️ KÖK PROBLEM AŞKARLANDI — MÜQAYİSƏ HƏDƏFİ SƏHV OLA BİLƏR:
--    Kurs fərqini (97) TƏK BAŞINA xaric etsək belə (J bəndi) nəticə 162-dir —
--    bu, artıq 286-dan AŞAĞIDIR. Yəni "debet klass 38-41 + otvet_ispoln=0"
--    bazası, Kurs fərqi çıxıldıqdan sonra, 286-ya ÇATMIR — əksinə, 286 bizim
--    bazamızdan BÖYÜKDÜR. Bu, əvvəlki fərziyyəni ("391 artıqdır, 105 sətir
--    çıxarılmalıdır") TƏRSİNƏ ÇEVİRİR.
--
--    Ehtimal: 286 — mühasibin XAM "Köçürmələr" vərəqinin ÜMUMİ sətir sayıdır
--    (bütün debet klasları, YALNIZ 38-41 YOX), "Hesabat" vərəqinin Kod-1
--    (D6, "Cəmi") xanası isə YALNIZ klass 38-41 üzrə SÜZÜLMÜŞ ALT-CƏMDİR və
--    286-dan FƏRQLİ (daha KİÇİK) bir ədəd ola bilər. Əgər belədirsə, bizim
--    391/402/162 ədədlərimizi 286 İLƏ YOX, birbaşa Hesabat!D6 (Kod 1, Cəmi)
--    xanası İLƏ tutuşdurmaq lazımdır — bu hələ EDİLMƏYİB.
--
--    ⇒ ZƏRURİ SUAL: mühasibin real Excel faylında "Hesabat" vərəqinin Kod=1
--      ("Cəmi") sətrinin D sütunu (Oktyabr 2026 üçün) HANSI ƏDƏDDİR? Bu,
--      391/402/162-dən HANSI BİRİNƏ (və ya heç birinə) uyğun gəlir?


-- =====================================================================
-- HƏDƏF DƏYİŞDİ (01.12.2026) — MÜHASİBİN REAL "Hesabat" vərəqi oxundu!
-- =====================================================================
-- Oktyabr 2026, Kod=1 ("Cəmi", sətir 49): Sayı=61, Həcm=140 610,72 ₼
--   Bankdaxili=0, Bankdankənar-ölkədaxili=60, Bankdankənar-ölkəxarici=1
--   Kağız daşıyıcı=48, Elektron (internet bankçılıq)=13  (48+13=61 ✓)
--
-- ✅ GÜCLÜ DOĞRULAMA: mühasibin "internet bankçılıq"=13 ədədi bizim L
--    bəndində təsdiqlədiyimiz 13 "(IB)" sənəd №-si ilə BİRƏ-BİR eynidir!
--
-- ⚠️ AMMA ƏSAS HƏDƏF 286 DEYİL, 61-DİR — bizim bazamız (391-402 sətir)
--    bundan 6-7 DƏFƏ ARTIQDIR. Hətta "(IB)" bayrağının özü tək başına
--    kifayət etmir: I.1-də document_source "(IB)" daşıyan BÜTÜN sətirlər
--    26-dır (20+6), mühasibin rəqəmi isə 13 — yəni bazamızdakı "(IB)"
--    sətirlərinin YARISI da kənar bir şeydir (yəqin "(IPS)(IB)(EC)" "(MILLION)"
--    kimi sistem əməliyyatlarının bir hissəsi "(IB)" bayrağını daşıyır,
--    amma MÜŞTƏRİ KÖÇÜRMƏSİ DEYİL).
--
-- =====================================================================
-- O) document_source × vid_operacii ÇARPAZ CƏDVƏLİ (Oktyabr, baza populyasiya)
--    Məqsəd: "(CREATED)" (250/402, ən böyük qrup) ilə Kurs fərqi (vid_operacii=97,
--    240) arasında ÖRTÜŞMƏ varmı? Əgər (CREATED) ≈ Kurs fərqi-dirsə, bu, sistem-
--    yaradılan FX əməliyyatlarıdır — genuine köçürmə DEYİL, xaric edilməlidir.
-- =====================================================================
SELECT t.document_source, t.vid_operacii, COUNT(*) sayi,
       SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
 GROUP BY t.document_source, t.vid_operacii
 ORDER BY sayi DESC;


-- =====================================================================
-- P) GÜCLÜ NAXIŞ TAPILDI (01.12.2026) — document_source='(CREATED)' ⟺
--    vid_operacii IN (96,97) TAM 1:1 (250=250) — sırf sistem-yaradılan
--    sətirlərdir, genuine köçürmə ilə ÖRTÜŞMÜR, TƏHLÜKƏSİZ xaric olunur.
--    Qalan 152 sətir HAMISI vid_operacii IS NULL-dur. M bəndinə görə bunun
--    60-ı kredit klass=11 (dövlət borcu+hesablar arası), 92-si klass=67
--    (KÖÇÜRMƏ HAQQI komissiyası). 60 ≈ hədəf 61 (cəmi 1 fərq)!
--    Bu sorğu 60-lıq qrupun içində document_source (13 IB / 48 kağız
--    bölgüsünü) necə yerləşdiyini göstərir.
-- =====================================================================
SELECT t.document_source,
       CASE WHEN SUBSTR(t.kredit,1,2) = '67' THEN 'KOMISSIYA(67)'
            WHEN SUBSTR(t.kredit,1,2) = '11' THEN 'KOCURME(11)'
            ELSE 'DIGER' END kredit_kateqoriya,
       COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.vid_operacii IS NULL
 GROUP BY t.document_source,
          CASE WHEN SUBSTR(t.kredit,1,2) = '67' THEN 'KOMISSIYA(67)'
               WHEN SUBSTR(t.kredit,1,2) = '11' THEN 'KOCURME(11)'
               ELSE 'DIGER' END
 ORDER BY t.document_source, kredit_kateqoriya;


-- =====================================================================
-- Q) GÜCLÜ NƏTİCƏ (01.12.2026) — "vid_operacii IS NULL AND kredit klass=11"
--    60 sətir verdi (13 IB + 47 kağız) — hədəf 61-ə (13 IB + 48 kağız) YALNIZ
--    1 sətirlə yaxındır, IB tərəfi TAM DƏQIQdir (13=13)!
--    Fərziyyə: çatışmayan 1 sətir mühasibin "bankdankənar (ölkəxarici)"
--    sətridir (1 sətir, 1327,50 ₼, TAM xarici valyutada — Hesabat sətir 64-66).
--    Xarici valyuta köçürməsi FƏRQLİ vid_operacii/kredit klassı daşıya bilər,
--    bizim "noise" (96/97) qrupunun İÇİNDƏ gizlənə bilər. Yoxla:
-- =====================================================================
SELECT t.recnum, t.date_oper, t.debet, t.kredit, t.kod_valuti,
       t.summa_v_inval, t.summa_v_nacval, t.vid_operacii,
       t.document_source, t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.kod_valuti <> 0
 ORDER BY t.vid_operacii, t.recnum;

-- =====================================================================
-- R) Q BƏNDİ 0 SƏTİR VERDİ (01.12.2026) — "kod_valuti <> 0" bu bazada HEÇ VAXT
--    baş vermir (bütün 402 sətirdə kod_valuti=0). Deməli "xarici valyutada"
--    sütunu (Excel E/G) kod_valuti-ə görə YOX, başqa əlamətə görə hesablanıb.
--
--    Mühasibin rəqəmi dəqiqdir: 1 sətir, TAM 1327,50 ₼ (F64=G64=1327,50 —
--    yəni BÜTÜN məbləğ "xarici valyutada" sayılır). Məbləğə görə BİRBAŞA
--    axtarırıq — bütün baza populyasiyasında (vid_operacii-dən asılı olmadan)
--    summa_v_nacval ≈ 1327,50 olan sətri tap:
-- =====================================================================
SELECT t.recnum, t.date_oper, t.debet, t.kredit, t.kod_valuti,
       t.summa_v_inval, t.summa_v_nacval, t.vid_operacii,
       t.document_source, t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.summa_v_nacval BETWEEN 1320 AND 1335
 ORDER BY t.vid_operacii, t.recnum;

-- =====================================================================
-- S) R BƏNDİ YANLIŞ SƏTİR TAPDI (01.12.2026) — tapılan tək sətir (recnum
--    22898273, 1324,54 ₼) vid_operacii=96 ("kreditin faizi"), document_source
--    "(CREATED)" idi — bu, artıq xaric etdiyimiz "noise" qrupunun özüdür,
--    HƏDƏF SƏTİR DEYİL (məbləğ də tam uyğun gəlmədi: 1324,54 ≠ 1327,50).
--
--    Yeni fərziyyə: "xarici valyutada" əlaməti kod_valuti-də YOX,
--    summa_v_inval-dadır (orijinal valyuta məbləği, AZN-ə çevrilmədən
--    ƏVVƏLKİ). Bu sütun sıfırdan fərqli olan BÜTÜN sətirləri (vid_operacii-
--    dən asılı olmadan, hətta "Kurs fərqi"=97 qrupunun İÇİNDƏ belə) tapaq —
--    bəlkə əsl müştəri köçürməsi səhvən 97-yə düşüb və bizim "noise" filtri
--    onu da xaric edir:
-- =====================================================================
SELECT t.recnum, t.date_oper, t.debet, t.kredit, t.kod_valuti,
       t.summa_v_inval, t.summa_v_nacval, t.vid_operacii,
       t.document_source, t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.summa_v_inval <> 0
 ORDER BY t.vid_operacii, t.recnum;

-- =====================================================================
-- T) S BƏNDİ DƏ 0 VERDİ (01.12.2026) — summa_v_inval BU BAZADA HƏMİŞƏ 0-dır.
--    Deməli "xarici valyutada" nə kod_valuti-də (Q), nə summa_v_inval-da (S)
--    GÖRÜNMÜR — bu sütunlar BU populyasiyada sadəcə işlədilmir.
--
--    Yeni fərziyyə: valyuta HESAB NÖMRƏSİNİN ÖZÜNDƏ kodlaşdırılıb (layihədə
--    artıq tanış naxış — bax GOAML ValyutaKoduAsync: hesabın 6-7-ci
--    simvolları valyuta kodudur, 00=AZN, 01=USD, 02=EUR və s.). KREDİT
--    hesabının bu iki simvolu "00"-dan FƏRQLİ olan HƏR hansı sətri (bütün
--    bazada, vid_operacii-dən asılı olmadan) axtaraq:
-- =====================================================================
SELECT t.recnum, t.date_oper, t.debet, t.kredit,
       SUBSTR(t.kredit, 6, 2) kredit_valyuta_kod,
       t.summa_v_nacval, t.vid_operacii, t.document_source, t.primechanie
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND SUBSTR(t.kredit, 6, 2) <> '00'
 ORDER BY t.vid_operacii, t.recnum;

-- =====================================================================
-- U) T BƏNDİ DƏ 0 VERDİ (01.12.2026) — ÜÇ CƏHD (kod_valuti, summa_v_inval,
--    hesab-nömrəsindəki valyuta kodu) HEÇ BİRİ bu populyasiyada "xarici
--    valyuta" əlaməti TAPMADI. Deməli "bankdankənar (ölkəxarici)" sətri bu
--    60-lıq (vid_operacii IS NULL + kredit klass=11) qrupun DAXİLİNDƏ
--    YOXDUR — başqa yerdə olmalıdır.
--
--    Yeni fərziyyə: bu sətir "Kurs fərqi" (vid_operacii=97) və ya "kreditin
--    faizi" (96) — yəni artıq "noise" (CREATED) kimi XARIC ETDİYİMİZ 250
--    sətrin İÇİNDƏDİR, AMMA onun KREDİT hesabı YENƏ DƏ klass=11 (genuine
--    cari hesab) ola bilər — FX əməliyyatının öz texniki tag-i (97) ilə
--    yanaşı, əsl pul YENƏ DƏ real bir müştəri hesabına düşə bilər.
--
--    Bu 250 sətrin (CREATED) daxilində kredit klass bölgüsünü yoxlayaq —
--    əgər klass=11 görünsə, bu, bizim kənarda qoyduğumuz əsl sətr ola bilər:
-- =====================================================================
SELECT t.vid_operacii, SUBSTR(t.kredit, 1, 2) kredit_klass,
       COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.debet, 1, 2) IN ('38', '39', '40', '41')
   AND t.vid_operacii IN (96, 97)
 GROUP BY t.vid_operacii, SUBSTR(t.kredit, 1, 2)
 ORDER BY t.vid_operacii, kredit_klass;

-- =====================================================================
-- V) HƏLL TAPILDI — mühasibin ƏSL, CANLI iş faylından (OVS_yeni_6.2.xlsx)
--
--    Düstürləri oxuyanda məlum oldu ki, "ölkəxarici" (bankdankənar xarici)
--    AYIRICISI heç vaxt valyuta sütunu (kod_valuti/summa_v_inval/hesab
--    rəqəmindəki valyuta rəqəmi) OLMAYIB — O, KREDİT HESABININ ÖZ KLASSI
--    (ilk 2 rəqəmi) imiş:
--        SUBSTR(kredit,1,2) = '11'        → ÖLKƏDAXİLİ (D16/D18/D20)
--        SUBSTR(kredit,1,2) IN ('15','35') → ÖLKƏXARİCİ (D21/D23/D25)
--
--    Əksik sətir (RECNUM axtarışı bu güçdən tapılmadı, çünki onun DEBET
--    hesabı "38/39/40/41" əhatəsindən KƏNARDA idi!):
--        debet  = 45023040020000400000   (klass 45, YOX "38-41")
--        kredit = 15025040001774000000   (klass 15 → ÖLKƏXARİCİ)
--        məbləğ = 1327.50 ₼
--        primechanie = "25-T-34 MELIIRTHKISH- BORCUN QAYTARILMASI -
--                       Cafarova Mirvari Hacı Aga qızı -
--                       Mahdi Seyed Esmaeil Saraf"
--
--    Yəni BÜTÜN əvvəlki sorğularımın (Q/S/T/U) "0 sətir" nəticəsi DÜZ idi —
--    sadəcə populyasiyanın ÖZÜ (SUBSTR(debet,1,2) IN (38,39,40,41)) bu
--    sətri ƏVVƏLCƏDƏN kənarda qoyurdu, hansı kriteriyanı sınasaydım da
--    fərq etməzdi.
--
--    Excel-in köçürmələr üçün DƏQIQ, təsdiqlənmiş (keşlənmiş nəticələrlə
--    yoxlanılmış) düstur xəritəsi:
--      G = SUBSTR(debet,1,2)      (debet klass, 2 rəqəm)
--      H = SUBSTR(debet,1,5)      (debet klass, 5 rəqəm — "istisna" hesablar üçün)
--      L = SUBSTR(kredit,1,2)     (kredit klass, 2 rəqəm — ƏSAS AYIRICI)
--      P = summa_v_nacval
--      S = "999" (mühasibin ƏL İLƏ yazdığı internet-bankçılıq bayrağı —
--                  arh_dd-dən DERİVƏ OLUNMUR, aşağı bax)
--
--    Excel-in CACHE-lənmiş (artıq hesablanmış) nəticələri ilə tam üst-üstə
--    düşür: D6 (Cəmi) = 61, F6 = 140 610,72 ₼, D16 (ölkədaxili) = 60,
--    D21 (ölkəxarici) = 1, D27 (kağız) = 48, D28 (elektron) = 13.
--
--    Aşağıdakı sorğu bu tam məntiqi Oracle-da YOXLAYIR — nəticə Excel-in
--    yuxarıdaki ədədləri ilə SƏTIR-SƏTIR üst-üstə düşməlidir:
-- =====================================================================
SELECT
    CASE
        WHEN SUBSTR(t.debet,1,2) = '41' OR SUBSTR(t.debet,1,5) IN ('45011','45023')
            THEN 'FİZİKİ'
        WHEN SUBSTR(t.debet,1,2) IN ('38','39','40')
            THEN 'HÜQUQİ'
    END AS sexs_statusu,
    CASE
        WHEN SUBSTR(t.kredit,1,2) = '11' THEN 'ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.kredit,1,2) IN ('15','35') THEN 'ÖLKƏXARİCİ'
    END AS destinasiya,
    COUNT(*) sayi,
    SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND ( SUBSTR(t.debet,1,2) IN ('38','39','40','41')
         OR SUBSTR(t.debet,1,5) IN ('45011','45023') )
   AND SUBSTR(t.kredit,1,2) IN ('11','15','35')
 GROUP BY
    CASE
        WHEN SUBSTR(t.debet,1,2) = '41' OR SUBSTR(t.debet,1,5) IN ('45011','45023')
            THEN 'FİZİKİ'
        WHEN SUBSTR(t.debet,1,2) IN ('38','39','40')
            THEN 'HÜQUQİ'
    END,
    CASE
        WHEN SUBSTR(t.kredit,1,2) = '11' THEN 'ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.kredit,1,2) IN ('15','35') THEN 'ÖLKƏXARİCİ'
    END
 ORDER BY 1, 2;

-- Gözlənilən nəticə (Excel-in kеşindən):
--   FİZİKİ   / ÖLKƏDAXİLİ  → sayi=35, hecm=27 438,44   (D18/F18)
--   FİZİKİ   / ÖLKƏXARİCİ  → sayi=1,  hecm=1 327,50    (D23/F23)
--   HÜQUQİ   / ÖLKƏDAXİLİ  → sayi=25, hecm=111 844,78  (D20/F20)
--   HÜQUQİ   / ÖLKƏXARİCİ  → sayi=0,  hecm=0           (D25/F25 — bu qrup boş çıxmalıdır)
--   CƏMİ (hamısı): sayi=61, hecm=140 610,72 ₼           (D6/F6)

-- =====================================================================
-- W) HƏLƏ AÇIQ QALAN — "internet bankçılıq" (13 sətir, 113 531,90 ₼)
--    arh_dd-dən DERİVƏ OLUNA BİLMİR.
--
--    Excel-də bu bayraq "Köçürmələr" raw vərəqinin M sütunudur — amma
--    13 sətrin HƏR BİRİNDƏ bu, mühasibin ƏL İLƏ yazdığı mətn dəyəridir
--    ('  999', boşluqlu), vid_operacii, primechanie, document_source
--    kimi HEÇ BİR arh_dd sütunu ilə BAĞLI DEYİL — 13 sətrin primechanie
--    mətnləri tam müxtəlifdir (müqavilə nömrələri, "DSMF", "Hesablar
--    arasi", "QAIME" və s.), heç birində "(IB)"/"internet" sözü keçmir.
--
--    Deməli bu, SİSTEMDƏ saxlanmayan, mühasibin ÖZ BİLDİYİ (çox güman
--    bank kanalının mənbə sistemindən, kağız üzərində, ya da yaddan)
--    bir təsnifatdır — Oracle-da heç bir sorğu bunu TAPA BİLMƏZ.
--
--    Qərar tələb olunur: (a) mühasib bu 13 sətrin DƏQIQ hansı criteriya
--    görə seçildiyini bilirmi (bəlkə document_source-un DAHA geniş,
--    Excel-ə köçürülməmiş bir hissəsində bir kanal kodu var)? (b) yoxsa
--    bu, HƏR ay mühasibin ƏL İLƏ işarələyəcəyi bir sahə kimi qalsın
--    (hesabatın "elektron şəbəkə" sətri avtomatik DEYİL, yarım-əl
--    doldurulan olsun)?

-- =====================================================================
-- X) MÜHASİBİN GÖNDƏRDİYİ DƏQİQ KRİTERİYA — IB bayrağı = NOMER_PACHKI=999
--    (arh_dd-nin ÖZ sütunu, DERİVƏ OLUNUR — Section W-nin "heç bir sütunla
--    bağlı deyil" qənaəti bu halda YANLIŞ İMİŞ; canlı sorğu ilə TƏSDİQ
--    OLUNDU: a.nomer_pachki=0999 and a.date_oper='05-10-2026' → 2 sətir,
--    hər ikisinin NOMER_PACHKI=999-dur).
--
--    VƏ: "Cari hesablardan aparılan köçürmələrin növünə görə" bölməsi üçün
--    KREDİT tərəfin populyasiyası 2-rəqəmli klass (11/15/35) ƏVƏZİNƏ
--    DƏQIQ 5-rəqəmli hesab prefiksi ilə məhdudlaşdırılmalıdır (mühasibin
--    birbaşa göndərdiyi şərt):
--        SUBSTR(a.kredit,1,5) IN ('11010','15025','35025','15020')
--    11010 → ÖLKƏDAXİLİ,  15025/35025/15020 → ÖLKƏXARİCİ.
-- =====================================================================
SELECT
    CASE
        WHEN SUBSTR(t.debet,1,2) = '41' OR SUBSTR(t.debet,1,5) IN ('45011','45023')
            THEN 'FİZİKİ'
        WHEN SUBSTR(t.debet,1,2) IN ('38','39','40')
            THEN 'HÜQUQİ'
    END AS sexs_statusu,
    CASE
        WHEN SUBSTR(t.kredit,1,5) = '11010' THEN 'ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.kredit,1,5) IN ('15025','35025','15020') THEN 'ÖLKƏXARİCİ'
    END AS destinasiya,
    COUNT(*) sayi,
    SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND ( SUBSTR(t.debet,1,2) IN ('38','39','40','41')
         OR SUBSTR(t.debet,1,5) IN ('45011','45023') )
   AND SUBSTR(t.kredit,1,5) IN ('11010','15025','35025','15020')
 GROUP BY
    CASE
        WHEN SUBSTR(t.debet,1,2) = '41' OR SUBSTR(t.debet,1,5) IN ('45011','45023')
            THEN 'FİZİKİ'
        WHEN SUBSTR(t.debet,1,2) IN ('38','39','40')
            THEN 'HÜQUQİ'
    END,
    CASE
        WHEN SUBSTR(t.kredit,1,5) = '11010' THEN 'ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.kredit,1,5) IN ('15025','35025','15020') THEN 'ÖLKƏXARİCİ'
    END
 ORDER BY 1, 2;

-- Eyni filtrlə ÜMUMİ (qruplaşdırmadan) cəmi — D6/F6 ilə birbaşa tutuşdurmaq üçün:
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND ( SUBSTR(t.debet,1,2) IN ('38','39','40','41')
         OR SUBSTR(t.debet,1,5) IN ('45011','45023') )
   AND SUBSTR(t.kredit,1,5) IN ('11010','15025','35025','15020');
-- Gözlənilən: sayi=61, hecm_azn=140 610,72 ₼ (D6/F6)

-- =====================================================================
-- Y) AÇIQ QALAN NÜANS (Section W-nin davamı) — "Hesablar arası" sətirləri
--    bu YENİ filtrdən DƏ KEÇİR, çünki onların kredit hesabı (11010...)
--    yeni siyahıdadır.
--
--    Excel-in raw "Köçürmələr" vərəqində 3 belə sətir var (hər üçünün
--    debet=40060000001690100001, primechanie="Hesablar arasi"):
--      05-10: kredit=11010000050000200000, 8 150,00 ₼
--      21-10: kredit=11010000020000200000, 64 600,00 ₼
--      22-10: kredit=11010000050000200000, 14 600,00 ₼
--    Üçü də M(S)=999 (yəni Excel bunları İB-nin 13 sətrinin İÇİNDƏ sayıb).
--
--    Yəni "hesabından çıxan köçürmələri götürək, öz hesab arasını yox"
--    qaydası DOĞRUDURSA, bu 3 sətir YUXARIDAKI X sorğusundan ƏLAVƏ
--    ÇIXARILMALIDIR — amma kredit-prefiks filtri (hətta 5-rəqəmli) bunu
--    AYIRD EDƏ BİLMİR, çünki "Hesablar arası" kredit-i DƏ elə 11010-dur.
--
--    Sual: bunları necə tanıyaq —
--      (a) DEBET = 40060000001690100001 (sabit, "texniki/hesablararası"
--          hesab) olduğu HƏR sətri çıxarmaqla? (bu hesab BAŞQA heç bir
--          sətirdə iştirak etmir, yoxlanılıb)
--      (b) PRIMECHANIE = 'Hesablar arasi' mətninə görə?
--      (c) yoxsa bu 3 sətir onsuz da 61/140610,72-nin İÇİNDƏDİR və
--          çıxarılmamalıdır — mənim "oz hesab arasini yox" ifadəsini
--          səhv anladığım bir haldır?
--
--    ✅ CAVAB (mühasib, "beli,0999 ve sene atdigim sert"): **(c) DOĞRUDUR** —
--    bu 3 "Hesablar arası" sətri ÇIXARILMIR, 61/140610,72-nin İÇİNDƏDİR
--    (ölkədaxili, kredit=11010 olduğu üçün). Heç bir əlavə exclusion
--    LAZIM DEYİL — Section X-in sorğusu DƏYİŞMƏDƏN DOĞRUDUR.
-- =====================================================================

-- =====================================================================
-- Z) SECTION W HƏLL OLUNDU — IB (D29=13, 113531,90 ₼) İNDİ ARH_DD-DƏN
--    TAM DERİVƏ OLUNUR. Mühasibin düsturu: NOMER_PACHKI=999 **VƏ** eyni
--    kredit siyahısı (Section X). "Hesablar arası" sətirləri bu IB
--    sayına DA daxildir (yuxarı Y-nin cavabı) — ayrıca exclusion yoxdur.
-- =====================================================================
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND ( SUBSTR(t.debet,1,2) IN ('38','39','40','41')
         OR SUBSTR(t.debet,1,5) IN ('45011','45023') )
   AND SUBSTR(t.kredit,1,5) IN ('11010','15025','35025','15020')
   AND t.nomer_pachki = 999;
-- Gözlənilən: sayi=13, hecm_azn=113 531,90 ₼ (D29/F29)

-- Kağız daşıyıcı (D27=48) = Cəmi(X, 61) − İB(Z, 13), eyni filtrlərlə TƏK
-- sorğuda (NOMER_PACHKI≠999 və ya NULL):
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.otvet_ispoln = 0
   AND t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                        AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND ( SUBSTR(t.debet,1,2) IN ('38','39','40','41')
         OR SUBSTR(t.debet,1,5) IN ('45011','45023') )
   AND SUBSTR(t.kredit,1,5) IN ('11010','15025','35025','15020')
   AND NVL(t.nomer_pachki, 0) <> 999;
-- Gözlənilən: sayi=48, hecm_azn=140610,72-113531,90=27 078,82 ₼ (D27/F27)

-- =====================================================================
-- AA) "KÖÇÜRMƏLƏR" (ÇIXAN) TƏRƏFİ TAM BAĞLANDI (X-Z, mühasib: "yoxladim,
--     X-Z duzdur"). İNDİ "DAXİLOLMALAR" (GƏLƏN) TƏRƏFİ — Excel-in
--     Daxilolmalar_mod sütun təyinatları (sətir 2-3-dən, formulalarla)
--     TƏSDİQ OLUNDU:
--
--       F = Daxilolmalar!F (DEBET, göndərən — "mənbə")
--       G = MID(F,2,2)   → DEBET 2-rəqəmli klass
--       H = MID(F,2,5)   → DEBET 5-rəqəmli prefiks
--       I = VALUE(MID(F,7,2)) → DEBET-dən "valyuta kodu"-bənzər ədəd (">0" ="xarici valyutada")
--       J = Daxilolmalar!H (KREDIT, alan — MÜŞTƏRİNİN ÖZ hesabı)
--       K = MID(J,2,2)   → KREDIT 2-rəqəmli klass (41=fiziki, 38/39/40=hüquqi)
--       L = MID(J,2,5)   → KREDIT 5-rəqəmli prefiks (41040/41045/41050/41055=sahibkar)
--       M = VALUE(MID(J,7,2)) → KREDİT-dən "valyuta kodu"-bənzər ədəd (">0" ="xarici valyutada")
--       O = Daxilolmalar!J (summa_v_nacval, məbləğ)
--
--     Yəni köçürmə-tərəfinin GÜZGÜSÜ: orada müştərinin öz hesabı DEBET idi
--     (pul çıxır), burada müştərinin öz hesabı KREDİT-dir (pul gəlir).
--     "Şəxs statusu" indi KREDİT-ə görə, "bankdaxili/bankdankənar" indi
--     DEBET-ə (göndərənə) görə təyin olunur.
--
--     Hesabat sətir 34-50-nin (D/E/F/G sütunları) TAM, DƏQIQ formula
--     mətni oxundu, bütün cəmlər (D34=294, D35=239, D36=89, D37=55,
--     D39=135, D40=85, D41=86, D42=50, D43=158, D44=154, D45=3, D46=4,
--     D47=1, D48=0, D49=0, D50=1 — və F-sütunundaki uyğun AZN-lər)
--     ARALARINDA ÖZ-ÖZÜNƏ TUTUŞDURULDU, HAMISI DÜZDÜR (D34=D39+D43+D47,
--     D35=D40+D44+D48, və s. — bütün toplamlar bir-birini TƏSDİQLƏYİR).
--
--     ÇIXARILAN HİPOTEZ (HƏLƏ ORACLE-DA SINANMAYIB, TƏSDİQ GÖZLƏNİLİR):
--
--     1. Populyasiya — KÖÇÜRMƏ TƏRƏFİNDƏN FƏRQLİ olaraq, formullarda
--        HEÇ BİR OTVET_ISPOLN şərti GÖRÜNMÜR (nə COUNTIFS-də, nə
--        SUMIFS-də). Üstəlik, raw "Daxilolmalar" vərəqinin sətir 3-ü
--        (B3=79) OTVET_ISPOLN=0 DEYİL, amma D40-ın cəminə (85) görünür
--        daxildir (K3=41, yəni kredit fiziki-dir). DEMƏLİ: Daxilolma
--        üçün OTVET_ISPOLN FİLTRİ YOXDUR — bu, MƏNTİQLİ görünür (gələn
--        pul üçün "cavab gözləmə" statusu mənasızdır, bu status yalnız
--        ÇIXAN tapşırıqlara aiddir), AMMA SUAL kimi qalır — TƏSDİQ LAZIMDIR.
--
--     2. Populyasiya filtri (təxmini): heç bir tarix-aralığından savayı
--        əlavə WHERE yoxdur — HƏR sətir (K:K klassı 41/38/39/40 olan)
--        sayılır, kredit-tərəfinə köçürmə-tərəfindəki kimi (11010/15025/
--        35025/15020) bir "icazəli siyahı" TƏTBİQ OLUNMUR — çünki gələn
--        pul HƏR mənbədən (kassa, başqa bank, xaricdən) gələ bilər, bunun
--        özü artıq "bankdaxili/bankdankənar" sualının CAVABIdır, populyasiya
--        ŞƏRTİ DEYİL.
--
--     3. Şəxs statusu (KREDİT-ə görə, köçürmənin DEBET-qaydasının güzgüsü):
--          FİZİKİ: SUBSTR(kredit,1,2)='41'
--          HÜQUQİ: SUBSTR(kredit,1,2) IN ('38','39','40')
--          (ondan) sahibkar: SUBSTR(kredit,1,5) IN ('41040','41045','41050','41055')
--
--     4. Bankdaxili/bankdankənar (DEBET-ə, göndərənə görə):
--          Bankdankənar-ÖLKƏDAXİLİ: SUBSTR(debet,1,2)='11' OR SUBSTR(debet,1,5)='25019'
--          Bankdankənar-ÖLKƏXARİCİ: SUBSTR(debet,1,2) IN ('15','35') OR
--              SUBSTR(debet,1,5) IN ('35025', ... 45023/45089 AÇIQ QALIR, bax aşağı)
--          Bankdaxili: NƏ YUXARIDAKI İKİSİNDƏN BİRİ DEYİL (yəni ÇIXARMA ilə,
--              Excel-in özü D40=COUNTIFS(K:K,41)-D44-D48 kimi yazdığı kimi)
--
--     AÇIQ QALAN 3 SUAL (HƏLƏ KODA/SORĞUYA YAZILMAYIB, mühasibdən təsdiq
--     gözləyir — hamısı BU AY (Oktyabr) üçün 0 töhfə verir, görünməz qalıb,
--     amma başqa ayda REAL rəqəmə təsir edə bilər):
--
--       a) D48 (fiziki, bankdankənar-ölkəxarici) COUNTIFS-i H:H,**45023**
--          işlədir, AMMA F48 (eyni sətrin SUMIFS-i) H:H,**35025** işlədir —
--          İKİSİ FƏRQLİ ƏDƏDDİR. Üstəlik D48-də olan G:G,**35** budağının
--          F48-də heç bir SUMIFS qarşılığı YOXDUR (F48-də yalnız G:G,15 var).
--          Hansı DOĞRUDUR — 45023, yoxsa 35025? (D49/F49, eyni "ölkəxarici"
--          bloku daxilindəki qonşu sətir, HƏR İKİSİNDƏ 35025 işlədir — bu,
--          45023-ün D48-də bir SƏHV/köhnə-qalıq ola biləcəyinə işarədir,
--          AMMA TƏSDİQSİZ FƏRZİYYƏDİR.)
--
--       b) D50 (hüquqi, bankdankənar-ölkəxarici) COUNTIFS-i yalnız G:G,15
--          + H:H,35025 budaqlarını yoxlayır (G:G,**35** budağı YOXDUR,
--          baxmayaraq ki D48-də var) — bu, QƏSDƏN, yoxsa unudulmuş budaqdır?
--
--       c) F50 (eyni sətrin SUMIFS-i) D50-nin 6 həddinə ƏLAVƏ olaraq
--          H:H,**45089** (K:K 38/39/40 ilə) 3 YENİ HƏDD DAŞIYIR — D50-nin
--          COUNTIFS-ində bu prefiksin HEÇ BİR qarşılığı yoxdur. Bu ay
--          0 töhfə verir (riyazi yoxlanıldı: D50=1, F50=28169 — əlavə
--          45089 budağı işə düşsəydi F50 ikiqat/səhv çıxardı). 45089 nə
--          üçün hüquqi-ölkəxarici-bankdankənar daxilolmada DEBET prefiksi
--          kimi işlənir? Köçürmə tərəfində bu prefiks HEÇ görünməmişdi.
-- =====================================================================

-- =====================================================================
-- BB) ƏSAS HİPOTEZİN CANLI ORACLE SINAĞI (3 açıq sual YOXDUR BURADA —
--     onlar bu ay 0 töhfə verdiyi üçün aşağıdakı sorğuya TƏSİR ETMİR,
--     əsas populyasiya/klassifikasiya məntiqini TƏK-TƏK yoxlamaq üçündür).
--     OTVET_ISPOLN şərti QƏSDƏN YAZILMAYIB (AA-1-ə bax) — nəticə
--     gözlənilənlə UYĞUN GƏLMƏSƏ, BİRİNCİ addım bu şərti (=0) əlavə edib
--     YENİDƏN sınamaqdır.
-- =====================================================================
SELECT
    CASE
        WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ'
        WHEN SUBSTR(t.kredit,1,2) IN ('38','39','40') THEN 'HÜQUQİ'
    END AS sexs_statusu,
    CASE
        WHEN SUBSTR(t.debet,1,2) = '11' OR SUBSTR(t.debet,1,5) = '25019'
            THEN 'BANKDANKƏNAR-ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.debet,1,2) IN ('15','35') OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089')
            THEN 'BANKDANKƏNAR-ÖLKƏXARİCİ'
        ELSE 'BANKDAXİLİ'
    END AS mensei,
    COUNT(*) sayi,
    SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
 GROUP BY
    CASE
        WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ'
        WHEN SUBSTR(t.kredit,1,2) IN ('38','39','40') THEN 'HÜQUQİ'
    END,
    CASE
        WHEN SUBSTR(t.debet,1,2) = '11' OR SUBSTR(t.debet,1,5) = '25019'
            THEN 'BANKDANKƏNAR-ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.debet,1,2) IN ('15','35') OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089')
            THEN 'BANKDANKƏNAR-ÖLKƏXARİCİ'
        ELSE 'BANKDAXİLİ'
    END
 ORDER BY 1, 2;
-- Gözlənilən (6 sətir):
--   FİZİKİ · BANKDAXİLİ            → sayi=85,  hecm=239 025,95 ₼ (D40/F40)
--   FİZİKİ · BANKDANKƏNAR-ÖLKƏDAXİLİ → sayi=154, hecm=86 255,87 ₼ (D44/F44)
--   FİZİKİ · BANKDANKƏNAR-ÖLKƏXARİCİ → sayi=0,   hecm=0 (D48/F48)
--   HÜQUQİ · BANKDAXİLİ            → sayi=50,  hecm=254 547,86 ₼ (D42/F42)
--   HÜQUQİ · BANKDANKƏNAR-ÖLKƏDAXİLİ → sayi=4,   hecm=67 807,00 ₼ (D46/F46)
--   HÜQUQİ · BANKDANKƏNAR-ÖLKƏXARİCİ → sayi=1,   hecm=28 169,00 ₼ (D50/F50)

-- Ümumi cəmi (D34/F34 ilə tutuşdurmaq üçün):
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41');
-- Gözlənilən: sayi=294, hecm_azn=675 805,68 ₼ (D34/F34)
-- =====================================================================

-- =====================================================================
-- SECTION CC — D48/D50-DƏKİ ÇİLPAQ G:G,15 VƏ G:G,35 HƏDDİ — "35"
-- SİNFİNİN GENİŞLİYİ TƏSDİQLƏNDİ (15 ayrı prefiks), "15" SİNFİ DƏ
-- GENİŞDİR (22 ayrı prefiks, ən böyüyü — 15910 — 13502 dəfə, HƏTTA
-- 15025-dən (10458) DƏ ÇOX). Amma istifadəçi haqlı bir etiraz etdi:
-- bu iki yoxlama YALNIZ debet prefiksinə baxırdı, KREDİT tərəfinin
-- (müştəri hesabı olub-olmadığının) HEÇ TƏSİRİNİ ALMIRDI — yəni "35"
-- sinfinin içində 15 prefiks olması TƏKBAŞINA heç nəyi sübut etmir,
-- çünki D48/D50-nin HƏR həddi `K:K,41` (və ya 38/39/40) ilə BİRLİKDƏ
-- yazılıb. Əsl sual: bu ƏLAVƏ prefikslər (35020, 15910 və s.) HEÇ VAXT
-- kredit=müştəri hesabı ilə BİRLİKDƏ gəlirmi?
--
-- Aşağıdakı sorğu DEBET prefiksini VƏ kredit sinfini BİRLİKDƏ göstərir —
-- əgər nəticədə YALNIZ 35025/15025/15020 (və bəlkə 11010-la bağlı
-- sətirlər) kredit=38/39/40/41 ilə cütləşirsə, G:G,15/G:G,35 bu KONKRET
-- formula üçün ZƏRƏRSİZDİR (nəzəri cəhətdən geniş, amma praktikada heç
-- vaxt artıq sətir gətirmir). Əgər BAŞQA prefikslər DƏ (35020, 15910
-- kimi) kredit=müştəri ilə cütləşirsə — demək G:G,15/G:G,35 HƏQİQƏTƏN
-- yanlış/artıq sətir sayır.

SELECT SUBSTR(t.debet,1,5) AS debet_prefiksi,
       CASE WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ (41)'
            ELSE 'HÜQUQİ (' || SUBSTR(t.kredit,1,2) || ')' END AS kredit_tipi,
       COUNT(*) sayi
  FROM odb.arh_dd t
 WHERE SUBSTR(t.debet,1,2) IN ('15','35')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
 GROUP BY SUBSTR(t.debet,1,5),
          CASE WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ (41)'
               ELSE 'HÜQUQİ (' || SUBSTR(t.kredit,1,2) || ')' END
 ORDER BY SUBSTR(t.debet,1,5), sayi DESC;

-- Gözlənilən (əgər formula qəsdən belə yazılıbsa): YALNIZ debet_prefiksi
-- = 35025, 15025, 15020 (və 11010 — amma o, "ölkədaxili" üçündür, bu
-- sorğuda GÖRÜNSƏ DƏ aşağıda ayrıca şərh olunacaq) sətirləri çıxmalıdır.
-- Başqa (35020, 35940, 15910 və s.) prefiks ÇIXARSA — G:G,15/G:G,35
-- HƏQİQƏTƏN artıq sətir sayır, D48/D50 düzəlməlidir.
--
-- ƏLAVƏ — eyni sualı "11" sinfi üçün də soruşmaq lazımdır (D44/D46-nın
-- ölkədaxili həddi — G:G,11 — EYNİ çılpaq 2-rəqəmli formada yazılıb):
SELECT SUBSTR(t.debet,1,5) AS debet_prefiksi,
       CASE WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ (41)'
            ELSE 'HÜQUQİ (' || SUBSTR(t.kredit,1,2) || ')' END AS kredit_tipi,
       COUNT(*) sayi
  FROM odb.arh_dd t
 WHERE SUBSTR(t.debet,1,2) = '11'
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
 GROUP BY SUBSTR(t.debet,1,5),
          CASE WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ (41)'
               ELSE 'HÜQUQİ (' || SUBSTR(t.kredit,1,2) || ')' END
 ORDER BY SUBSTR(t.debet,1,5), sayi DESC;
-- Gözlənilən: YALNIZ debet_prefiksi=11010 çıxmalıdır (D44/D46-nın "ÖLKƏDAXİLİ"
-- həddinin özü elə bu prefiksə görə işləyir ki).
-- =====================================================================

-- =====================================================================
-- SECTION DD — SECTION CC-NİN NƏTİCƏSİ: G:G,15/G:G,35/G:G,11 "SƏHV
-- OVERBROAD" FƏRZİYYƏSİ GERİ ÇƏKİLDİ
--
-- Real nəticə (kreditlə BİRGƏ qruplaşdırılmış):
--   "15"/"35" sinfi → debet_prefiksi IN (15020, 15025, 35015, 35020,
--      35025, 35090, 35110, 35190) HAMISI kredit=38/39/40/41 ilə REAL
--      həcmdə gəlir (35090 tək başına 101 sətir — nadir/təsadüfi deyil).
--   "11" sinfi → debet_prefiksi IN (11010, 11020) hər ikisi real həcmdə
--      gəlir (11020 — 55 sətir).
--
-- Deməli SECTION AA/CC-dəki "G:G,35/G:G,15/G:G,11 hədsiz genişdir, demək
-- SƏHVDİR" NƏTİCƏSİ YANLIŞ İDİ — səbəb: o sorğu YALNIZ debet prefiksinin
-- ÜMUMİ genişliyinə (kreditdən asılı olmayaraq) baxırdı, bu da kredit=
-- müştəri hesabı olan REAL əməliyyatlarla heç əlaqəsi olmayan min-
-- lərlə texniki/bankdaxili sətri DƏ sayırdı. Kreditlə BİRGƏ baxanda
-- "15"/"35"/"11" siniflərinin HƏR BİRİNİN daxilində BİRDƏN ÇOX alt-hesab
-- (təkcə 35025/11010 yox) REAL müştəri əməliyyatı ilə gəlir — bu, 2-
-- rəqəmli sinif testinin (G:G,15/G:G,35/G:G,11) QƏSDƏN BELƏ YAZILMIŞ
-- (sinifin BÜTÜN alt-hesablarını eyni dəhliz kimi götürmək) OLA
-- biləcəyini göstərir, "ekrandan qaçmış səhv" OLMAYA BİLƏR.
--
-- NƏTİCƏ: Section BB-dəki populyasiya/klassifikasiya fərziyyəsi
-- (SUBSTR(debet,1,2) IN ('15','35') OR SUBSTR(debet,1,5)='35025') artıq
-- DƏYİŞMİR — o, onsuz da Excel-in bütöv-sinif məntiqini (G:G,15/G:G,35)
-- əks etdirirdi, narıqlaşdırılmamışdı. Yeni iş YOXDUR, Section BB-ni
-- işlətmək kifayətdir.
--
-- QALAN YEGANƏ HƏQİQƏTƏN AÇIQ SUAL — D48-in `H:H,45023` ilə F48/D49/
-- F49/D50/F50-nin `H:H,35025` arasındakı uyğunsuzluq (Section AA-nın
-- 1-ci sualı). Oktyabr üçün fərqi yoxdur (D48-in öz `G:G,35` həddi
-- artıq 35025-i də əhatə edir, nəticə hər iki halda 0 qalır — çünki
-- Oktyabrda ÜMUMİYYƏTLƏ "35" sinfinin fiziki-kredit ilə heç bir sətri
-- yoxdur), AMMA başqa ayda (35-sinifli sətir var, AMMA yalnız 45023-ə
-- uyğun deyilsə) rəqəmi poza bilər — mühasiblə yoxlanılmalı, bu ayın
-- hesabatını BLOKLAMIR.
-- =====================================================================

-- =====================================================================
-- SECTION EE — MÜHASİBDƏN TƏSDİQ: 45023 DOĞRUDUR, 35025 (F48/D49/F49/
-- D50/F50) UNUDULUB — AMMA Oktyabrın KONKRET sətri hələ YOXLANMAYIB
--
-- İstifadəçi mühasibdən soruşub: "45023 olmalıdır, sadəcə o birilərində
-- (F48/D49/F49/D50/F50) yaddan çıxıb" — yəni 35025 SƏHVDİR, bütün bu
-- sahələrdə 45023 YAZILMALIDIR.
--
-- DİQQƏT — bu dəyişikliyi kor-koranə tətbiq etməzdən əvvəl: D50/F50-nin
-- Oktyabr üçün CARİ cached dəyəri (sayi=1, hecm=28 169,00 ₼) elə HAZIRKI
-- `H:H,35025` testinə görə çıxıb. Əgər bu KONKRET sətrin əsl debet dəyəri
-- "35025..."-dirsə (YOX "45023..."), test `45023`-ə keçəndə bu sətr
-- İTİRİLƏR (D50/F50 Oktyabr üçün 0 olar) — bu, mühasibin ÖZ Oktyabr
-- Excel-inin bu xanasının da (bilmədən) səhv ola biləcəyi deməkdir, SADƏCƏ
-- formula-tutarlılığı məsələsi deyil. Əvvəlcə bu sətri TAPIB görmək lazımdır:

SELECT t.date_oper, t.debet, t.kredit, t.summa_v_nacval,
       SUBSTR(t.debet,1,2) AS debet_2reqemli,
       SUBSTR(t.debet,1,5) AS debet_5reqemli
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40')
   AND (SUBSTR(t.debet,1,2) IN ('15','35')
        OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089'))
 ORDER BY t.date_oper;

-- Gözlənilən: 1 sətir, hecm=28 169,00 ₼ (D50/F50-ün cari cached dəyəri) —
-- bu sətrin DEBET_5REQEMLI-si NƏDİRSƏ (35025, 45023, yoxsa başqa bir "15"/
-- "35" prefiksi), D50/F50-nin düzgün formulu ONUN ÜSTÜNDƏN qurulmalıdır,
-- mühasibin "45023 doğrudur" sözü ilə TƏRS çıxsa belə — real sətir qaliblə.
-- =====================================================================

-- =====================================================================
-- SECTION FF — Section EE-nin NƏTİCƏSİ: sətir TAPILDI, DEBET=35025-dir,
-- 45023 DEYİL. Mühasibin "45023 olmalıdır, yaddan çıxıb" sözü İLƏ
-- TƏRS — BU, hər ikisinin DOĞRU ola biləcəyini göstərir, "əvəz" yox,
-- "əlavə" lazım olduğunu (01.12.2026)
-- =====================================================================
--
-- Canlı nəticə (Oktyabr 2026, D50/F50-nin yeganə sətri):
--   DATE_OPER=19-10-2026, DEBET=35025010000001600000,
--   KREDIT=4016001000198490000, SUMMA_V_NACVAL=28169,
--   DEBET_2REQEMLI=35, DEBET_5REQEMLI=35025
--
-- Bu, D50/F50-nin "sayi=1, hecm=28169.00 ₼" dediyi REAL sətirdir.
-- Prefiks DƏQIQ 35025-dir — 45023 DEYİL.
--
-- NƏTİCƏ: mühasibin "45023 olmalıdır, o birilərində yaddan çıxıb" sözünü
-- HƏRFİ (əvəzetmə: 35025 → 45023) tətbiq etsəydik, bu REAL sətir D50/F50-
-- dən İTƏRDİ — Oktyabrın onsuz da düzgün olan rəqəmini POZARDIQ.
--
-- Ən məntiqli uzlaşma: 35025 VƏ 45023 İKİSİ DƏ doğru, AYRI "ölkəxarici"
-- dəhliz hesabıdır. "Yaddan çıxıb" sözü ƏVƏZETMƏ yox, ƏLAVƏ etmək demək
-- ola bilər:
--   - D48/F48 (indi YALNIZ 45023) → həm 45023, həm 35025 test etməlidir
--   - D49/F49, D50/F50 (indi YALNIZ 35025) → həm 35025, həm 45023
-- Yəni altı formulun HAMISI eyni iki-prefiksli OR şərtinə (H:H,"45023"
-- + H:H,"35025") simmetrik keçsin — heç biri o birini əvəz etməsin.
--
-- Bu fərziyyəni TƏSDİQLƏMƏK üçün mühasibdən YALNIZ bir sual qalır:
--   "45023 VƏ 35025 — hər ikisi öz aralarında FƏRQLİ, amma hər ikisi
--   ölkəxarici-bankdankənar hesab kimi DOĞRU sayılırmı? Yoxsa biri
--   digərinin köhnə/səhv yazılışıdırmı (yəni EYNİ hesabın iki adı)?"
-- Cavab "hər ikisi doğru, ayrı hesablardır"dırsa — yuxarıdakı "hər ikisinə
-- OR" həlli tətbiq olunacaq. Cavab "biri digərinin səhvidir"dirsə — onda
-- HAZIRKI 35025 saxlanmalıdır (çünki REAL sətir onu sübut edir), 45023
-- isə YALNIZ D48-in ÖZÜNDƏ, köhnə bir fərqli səbəblə qala bilər.
-- =====================================================================

-- =====================================================================
-- SECTION GG — MÜHASİB TƏSDİQLƏDİ: "35025 VƏ 45023 HƏR İKİSİ DOĞRU,
-- AYRI HESABDIR" — Section BB-nin formulu YENİLƏNDİ (01.12.2026)
--
-- Həll tətbiq olundu: Section BB-nin "mensei" CASE-i (HƏM SELECT, HƏM
-- GROUP BY-dakı) indi `SUBSTR(t.debet,1,5) IN ('35025','45023')` yazır —
-- köhnə `= '35025'` əvəzinə.
--
-- VACİB RİYAZİ QEYD — niyə bu, D50/F50-nin Oktyabr nəticəsini POZMUR:
-- `35025` ÖZÜ onsuz da `SUBSTR(debet,1,2)='35'` şərtinin İÇİNDƏDİR (bax
-- Section EE-nin tapdığı real sətir: debet=35025..., 2-rəqəmli="35") —
-- yəni bu 5-rəqəmli termin 35025-ə görə yazılması HƏMİŞƏ REDUNDANT
-- olub, `G:G,35` (bare-sinif) testi onsuz da onu tuturdu. 5-rəqəmli
-- terminin ƏSL məqsədi "35"/"15" SİNİFİNDƏ OLMAYAN, AYRI bir sinfin
-- (burada: "45") konkret alt-hesabını (45023) ƏLAVƏ etməkdir. Deməli:
--   - 35025-i saxlamaq/silmək HEÇ NƏYƏ təsir etmir (redundant idi);
--   - 45023-ü əlavə etmək ISƏ əsl, çatışmayan budaqdır (mühasibin
--     "yaddan çıxıb" dediyi KONKRET bu idi).
-- Bu səbəbdən hər iki prefiksi birgə test edən forma (`IN ('35025',
-- '45023')`) EYNİ ANDA həm Oktyabrın mövcud rəqəmini qoruyur (35025
-- artıq G:G,35-dən keçir), həm D48-in çatışmayan 45023 budağını BÜTÜN
-- altı xanaya (D48/F48/D49/F49/D50/F50) simmetrik gətirir.
--
-- QALAN AÇIQ SUAL (Section AA-nın "c" bəndi) — `45089` HƏLƏ
-- İZAH OLUNMAYIB. Faylın başındaki qeyd (sətir 31) onu `45011`/`45023`/
-- `35025` ilə EYNİ qrupda sadalayır — yəni "45"/"35" ölkəxarici dəhlizinin
-- DAHA GENİŞ, 4-üzvlü bir açıq siyahısı ola bilər. Bu ay (Oktyabr) 45089
-- 0 töhfə verir (F50-nin öz SUMIFS-i onu daşıyır, D50-nin COUNTIFS-i
-- YOX) — mühasibdən eyni formada soruşulmalıdır: "45089 DƏ eyni
-- ölkəxarici dəhlizin AYRI, doğru bir hesabıdırmı?" Cavab müsbətdirsə,
-- `IN ('35025','45023','45089')`-ə genişlənəcək, mənfi/naməlumdursa
-- hazırkı (45089-suz) forma saxlanılacaq.
-- =====================================================================

-- =====================================================================
-- SECTION HH — MÜHASİB TƏSDİQLƏDİ: "45089 GƏLƏN KÖÇÜRMƏLƏRDƏ İSTİFADƏ
-- OLUNUR" — Section BB sonuncu dəfə yeniləndi (01.12.2026)
--
-- Cavab: "bu gelen kocurmelerde istifade olunur" — yəni 45089 REAL,
-- gələn köçürmə (daxilolma) tərəfinə aid bir hesabdır, 35025/45023 İLƏ
-- EYNİ "ölkəxarici-bankdankənar" dəhlizinin ÜÇÜNCÜ üzvüdür.
--
-- Section BB-nin `mensei` CASE-i (HƏM SELECT, HƏM GROUP BY) indi
-- `SUBSTR(t.debet,1,5) IN ('35025','45023','45089')` yazır.
--
-- DİQQƏT — `45011` BU SİYAHIYA DAXİL EDİLMƏDİ: o, faylın BAŞ qeydində
-- (sətir 31) eyni qrupda sadalansa da, kodda (sətir 583/599/603/659/
-- 675/679/697/745/758) ARTIQ FƏRQLİ bir məqsədlə — "FİZİKİ (41)" şəxs
-- statusunun bankdaxili istisnası kimi — istifadə olunur, bu "ölkəxarici"
-- dəhlizi İLƏ heç bir əlaqəsi yoxdur. İkisini qarışdırmaq SƏHV olardı.
--
-- Beləliklə Section AA-nın ÜÇ açıq sualının (a/b/c) ÜÇÜ DƏ İNDİ BAĞLIDIR:
--   a) 45023 vs 35025 → hər ikisi doğru, HƏR İKİSİ TEST OLUNUR (Section GG)
--   b) D50-nin G:G,35 budağı çatışmazlığı → Section BB-nin BİRLƏŞDİRİLMİŞ
--      (fiziki/hüquqi üçün EYNİ) mensei-CASE-i onsuz da HƏR iki şəxs
--      statusuna eyni debet-şərti tətbiq edir — bu uyğunsuzluq Excel-in
--      ÖZ formulları arasında qalır, bizim SQL hipotezimizdə yoxdur.
--   c) 45089 nə üçündür → gələn köçürmə, eyni dəhlizin üçüncü üzvü (bu bölmə)
--
-- NÖVBƏTİ ADDIM: Section BB-ni (indi tam yenilənmiş CASE-lə) canlı Oracle-da
-- işlədib 6-sətirlik gözlənilən bölgünü (xüsusən FİZİKİ·ÖLKƏXARİCİ=0,
-- HÜQUQİ·ÖLKƏXARİCİ=1/28169₼) VƏ ümumi cəmi (294 sətir/675805,68₼)
-- TƏSDİQLƏMƏK.
-- =====================================================================

-- =====================================================================
-- SECTION II — Section BB CANLI SINANDI: ÖLKƏDAXİLİ/ÖLKƏXARİCİ TƏQRİBƏN
-- DÜZ ÇIXDI, "BANKDAXİLİ" (ELSE/qalıq budaq) İSƏ 2-3 DƏFƏ ŞİŞİB — AMMA
-- MƏBLƏĞ DEMƏK OLAR DƏYİŞMƏYİB (01.12.2026)
--
-- Real nəticə (Oktyabr 2026):
--   FİZİKİ·ÖLKƏDAXİLİ      → 154/86255,87 (gözlənilən: 154/86255,87) ✅ TAM DÜZ
--   HÜQUQİ·ÖLKƏXARİCİ      → 1/28169       (gözlənilən: 1/28169,00)   ✅ TAM DÜZ
--   HÜQUQİ·ÖLKƏDAXİLİ      → 5/68172       (gözlənilən: 4/67807,00)  ⚠️ 1 sətir/365₼ artıq
--   FİZİKİ·BANKDAXİLİ      → 232/240815,83 (gözlənilən: 85/239025,95) ❌ sayı 2,7× ŞİŞİB
--   HÜQUQİ·BANKDAXİLİ      → 181/254401,62 (gözlənilən: 50/254547,86) ❌ sayı 3,6× ŞİŞİB
--   ÜMUMİ                  → 573/677814,32 (gözlənilən: 294/675805,68)
--
-- DİQQƏT — `otvet_ispoln=0` filtri Section AA-1-in ÖZÜNDƏ (sətir 793-800)
-- artıq RƏDD EDİLİB: raw "Daxilolmalar" vərəqinin sətir 3-ü (OTVET_ISPOLN
-- ≠ 0) D40-ın cəminə (85) DAXİLDİR — bu filtri indi əlavə etsək, HƏQİQƏTƏN
-- doğru bir sətri İTİRƏRDİK. Section BB-nin öz başlığındaki (sətir 852-854)
-- "əvvəlcə otvet_ispoln=0 sına" planı KÖHNƏ, bu tapıntıdan ƏVVƏLKİ bir
-- qeyddir — artıq izlənilmir.
--
-- Əsl ip ucu: D40-ın Excel düsturu ÇIXARMA ilə yazılıb —
-- `D40 = COUNTIFS(K:K,41) − D44 − D48` (sətir 819-820). "Bankdaxili"
-- Excel-də MÜSTƏQİL bir şərt DEYİL, sadəcə QALIQdır. Say 2-3× şişib,
-- məbləğ demək olar dəyişməyibsə — bizim "ümumi say" (heç bir əlavə
-- şərtsiz, bütün kredit=müştəri sətirləri) Excel-in raw vərəqinin
-- DAŞIMADIĞI, kiçik/az-məbləğli ƏLAVƏ sətirlər daşıyır. Bu, CLAUDE.md-dəki
-- "PİD Gündəlik Kredit Ödənişləri" bölməsindəki eyni hadisəyə (bir real
-- hərəkətin İKİNCİ, daxili/yenidən-təsnifat addımının AYRI sətir kimi
-- görünməsi) bənzəyir — TƏXMİN ETMƏDƏN, "Bankdaxili" qrupunun daxilində
-- DEBET-in hansı sinifdən gəldiyini canlı datada görmək lazımdır:

SELECT
    CASE WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ' ELSE 'HÜQUQİ' END AS sexs,
    SUBSTR(t.debet,1,2) AS debet_sinfi,
    SUBSTR(t.debet,1,5) AS debet_5reqemli,
    COUNT(*) sayi,
    SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
   AND NOT (SUBSTR(t.debet,1,2) = '11' OR SUBSTR(t.debet,1,5) = '25019')
   AND NOT (SUBSTR(t.debet,1,2) IN ('15','35') OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089'))
 GROUP BY
    CASE WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ' ELSE 'HÜQUQİ' END,
    SUBSTR(t.debet,1,2), SUBSTR(t.debet,1,5)
 ORDER BY sexs, sayi DESC;

-- Məqsəd: "Bankdaxili" (yəni heç nə ÖLKƏDAXİLİ/ÖLKƏXARİCİ olmayan) qalıq
-- populyasiyasının DEBET sinfi/alt-hesab üzrə bölgüsünü görmək. Gözlənilən
-- NƏTİCƏ YOXDUR (hələ bilinmir) — amma axtarılan əlamət: AZ MƏBLƏĞLİ, ÇOX
-- SAYLI bir (və ya bir neçə) debet alt-hesab QRUPU (çox güman, "41"
-- sinfinin özü — yəni müştəridən-müştəriyə DAXİLİ köçürmə, YA DA kiçik bir
-- GL/texniki alt-hesab) ÜMUMİ sayın böyük hissəsini tutmalıdır ki, bu,
-- "ikinci, daxili addım" nəzəriyyəsini TƏSDİQLƏSİN.
--
-- ƏLAVƏ TEST — eyni (DATE_OPER, DEBET, KREDIT, SUMMA_V_NACVAL) 4-lüyünün
-- TƏKRARLANIB-TƏKRARLANMADIĞINI (dəqiq dublikat sətir) yoxlamaq:
SELECT t.date_oper, t.debet, t.kredit, t.summa_v_nacval, COUNT(*) tekrar_sayi
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
   AND NOT (SUBSTR(t.debet,1,2) = '11' OR SUBSTR(t.debet,1,5) = '25019')
   AND NOT (SUBSTR(t.debet,1,2) IN ('15','35') OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089'))
 GROUP BY t.date_oper, t.debet, t.kredit, t.summa_v_nacval
HAVING COUNT(*) > 1
 ORDER BY tekrar_sayi DESC;
-- Məqsəd: əgər bu sorğu çoxlu sətir qaytarırsa (tekrar_sayi=2 və ya çox),
-- demək HƏQİQƏTƏN dəqiq dublikat sətirlər var (storno/təkrar yazılış) —
-- bu, "Bankdaxili"nin niyə şişdiyinin BİRBAŞA sübutu olardı.
-- =====================================================================

-- =====================================================================
-- SECTION JJ — Section II CANLI SINANDI: KÖK SƏBƏB TAPILDI — DEBET
-- SİNFİ "86" (ALT-HESAB 86220), DUBLİKAT YOXDUR (01.12.2026)
--
-- 2-ci sorğu (dəqiq dublikat yoxlaması) → 0 sətir. Storno/təkrar-yazılış
-- NƏZƏRİYYƏSİ TAMAMİLƏ RƏDD EDİLDİ.
--
-- 1-ci sorğu (debet sinfi bölgüsü) → kök səbəb DƏQİQ TAPILDI:
--   FİZİKİ: debet_sinfi=86, debet_5reqemli=86220 → 147 sətir, cəmi 1789,88 ₼
--   HÜQUQİ: debet_sinfi=86, debet_5reqemli=86220 → 132 sətir, cəmi  218,76 ₼
--
-- Riyazi SÜBUT (bu TƏK sətiri "Bankdaxili" populyasiyasından çıxaranda):
--   FİZİKİ: 232-147=85 sətir, 240815,83-1789,88=239025,95 ₼
--           → gözlənilən D40/F40 (85/239025,95 ₼) İLƏ **DƏQİQ, 100% UYĞUN**.
--   HÜQUQİ: 181-132=49 sətir, 254401,62-218,76=254182,86 ₼
--           → gözlənilən D42/F42 (50/254547,86 ₼) İLƏ YAXIN, AMMA 1 sətir/
--             365,00 ₼ fərq qalır (aşağı, Section KK-da ayrıca araşdırılır).
--
-- `86220` — ÇOX sətir (147+132=279), AZ məbləğ (ortalama FİZİKİ-də ~12₼,
-- HÜQUQİ-də ~1,66₼) — bu nümunə TEXNİKİ/GÜNDƏLİK MÜHASİBAT YAZILIŞINA
-- (çox güman hesablanmış faiz və ya oxşar avtomatik accrual) işarədir,
-- REAL "gələn köçürmə" DEYİL — buna görə mühasibin raw "Daxilolmalar"
-- vərəqində HEÇ görünmür.
--
-- TƏKLİF (HƏLƏ TƏTBİQ EDİLMƏYİB, mühasib təsdiqi gözlənilir): Section BB-nin
-- əsas populyasiya WHERE-inə `AND SUBSTR(t.debet,1,5) <> '86220'` (və ya
-- daha geniş, `SUBSTR(t.debet,1,2) <> '86'`) əlavə edilməlidir.
--
-- SUAL (mühasibə): "86220 (və ya ümumiyyətlə 86 sinfi) hesablanmış faiz/
-- texniki mühasibat yazılışıdırmı? Yoxsa bu, HƏQİQƏTƏN hər hansı real
-- 'gələn köçürmə' formasıdır?" — cavab "texnikidir, köçürmə deyil"-dirsə,
-- bu sinif TAMAMİLƏ xaric ediləcək.
-- =====================================================================

-- =====================================================================
-- SECTION KK — QALAN KİÇİK FƏRQ (HÜQUQİ, 1 SƏTIR/365₼) — "ÖLKƏDAXİLİ"
-- ilə "BANKDAXİLİ" ARASINDA YANLIŞ YERDƏ (01.12.2026)
--
-- Section BB-nin canlı nəticəsində HÜQUQİ·ÖLKƏDAXİLİ = 5/68172 idi,
-- gözlənilən (D46/F46) isə 4/67807,00 — fərq DƏQİQ +1 sətir/+365,00 ₼.
-- Section II-dən (86220 çıxarıldıqdan sonra) HÜQUQİ·BANKDAXİLİ = 49/
-- 254182,86 idi, gözlənilən (D42/F42) 50/254547,86 — fərq DƏQİQ -1 sətir/
-- -365,00 ₼. İKİ FƏRQ BİR-BİRİNİ TAM ÖRTÜR — deməli BİR, HÜQUQİ, 365,00 ₼
-- məbləğli sətir hazırda "ÖLKƏDAXİLİ" (debet sinfi='11' və ya debet=25019)
-- kimi sayılır, AMMA Excel-ə görə "BANKDAXİLİ" olmalıdır.
--
-- Bu sətri tapmaq üçün:
SELECT t.date_oper, t.debet, t.kredit, t.summa_v_nacval,
       SUBSTR(t.debet,1,5) AS debet_5reqemli
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40')
   AND (SUBSTR(t.debet,1,2) = '11' OR SUBSTR(t.debet,1,5) = '25019')
 ORDER BY t.date_oper;
-- Gözlənilən: 5 sətir (D46/F46-nın HAZIRKI, SƏHV cəmi) — içindən MƏBLƏĞİ
-- 365,00 ₼ olan BİR sətri tapıb onun DEBET_5REQEMLI-sinə bax. Əgər bu,
-- "11020"-dirsə (D44/D46-nın bare "11" sinfi testinin HƏDDİNDƏN artıq
-- geniş olduğunu göstərər, YALNIZ "11010" doğru ola bilər) — bunu da
-- mühasibdən soruş.
-- =====================================================================

-- =====================================================================
-- SECTION LL — Section KK CANLI SINANDI: 365₼ SƏTRİN DEBET_5REQEMLI-si
-- "25019"-DUR, "11020" DEYİL (01.12.2026)
--
-- Nəticə: DATE_OPER=12-10-2026, DEBET=2501900000000300006,
-- KREDIT=4006... (sinif 40, HÜQUQİ), SUMMA_V_NACVAL=365,00,
-- DEBET_5REQEMLI=25019.
--
-- Bu, "11 sinfi həddindən artıq genişdir" nəzəriyyəsini TAMAMİLƏ RƏDD
-- EDİR — problem bare "11" sinfində DEYİL, MƏHZ "25019" İSTİSNA ŞƏRTİNDƏ.
--
-- YENİ FƏRZİYYƏ: `25019` istisnası YALNIZ KREDİT=FİZİKİ (sinif 41) olanda
-- doğrudur, KREDİT=HÜQUQİ (sinif 38/39/40) olanda bu sətir "BANKDAXİLİ"
-- qalmalıdır (ÖLKƏDAXİLİ-yə DÜŞMƱMƏLİDİR). Bu, HƏR İKİ fərqi (ÖLKƏDAXİLİ-
-- nin +1/+365, BANKDAXİLİ-nin -1/-365) BİR ANDA düzəldərdi.
--
-- AMMA bunu tətbiq etməzdən əvvəl YOXLAMALI OLAN RİSK: FİZİKİ tərəf artıq
-- (Section AA-da, 86220-a TOXUNMADAN BELƏ) DƏQIQ uyğun gəlirdi (154/
-- 86255,87 ₼) — əgər "25019" istisnası FİZİKİ tərəfdə də HEÇ bir sətirə
-- təsir ETMİRSƏ (bu ay heç bir FİZİKİ sətri "25019" ilə uyğun gəlmirsə),
-- onda 25019-u YALNIZ HÜQUQİ-dən çıxarmaq TAM TƏHLÜKƏSİZDİR. ƏGƏR FİZİKİ-
-- də DƏ "25019" ilə uyğun gələn sətir(lər) VARSA — demək FİZİKİ-nin hazırkı
-- dəqiq uyğunluğu BU sətir(lər)ə görədir, və 25019-u ümumiyyətlə silmək
-- (hər iki tərəfdən) FİZİKİ-ni POZARDI — bu halda 25019 HƏR İKİ tərəf üçün
-- doğrudur, VƏ 365₼-lik sətrin başqa, HƏLƏ tapılmamış bir xüsusiyyəti
-- (məs. KREDİT-in özünün 5-rəqəmli alt-hesabı) səbəb olmalıdır.
--
-- Bunu ayırd etmək üçün: FİZİKİ (kredit sinfi=41) tərəfdə bu ay "25019"
-- debet-prefiksli HEÇ bir sətir var, ya yoxdur?
SELECT t.date_oper, t.debet, t.kredit, t.summa_v_nacval
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) = '41'
   AND SUBSTR(t.debet,1,5) = '25019'
 ORDER BY t.date_oper;
-- Gözlənilən İKİ MÜMKÜN NƏTİCƏ:
--   (a) 0 sətir → "25019" FİZİKİ-yə heç toxunmur, deməli onu YALNIZ
--       HÜQUQİ-dən çıxarmaq (CASE-i sexs_statusuna görə ASİMMETRİK etmək)
--       TAM TƏHLÜKƏSİZDİR, FİZİKİ-nin mövcud dəqiq uyğunluğuna TOXUNMAZ.
--   (b) 1+ sətir → FİZİKİ-nin hazırkı dəqiq uyğunluğu bu sətir(lər)dən
--       ASILIDIR, "25019" həqiqətən HƏR İKİ tərəf üçün doğrudur, VƏ 365₼-
--       lik HÜQUQİ sətrinin BANKDAXİLİ-yə düşməsinin SƏBƏBİ BAŞQA bir
--       amil olmalıdır (ayrıca araşdırma lazımdır).
-- =====================================================================

-- =====================================================================
-- SECTION MM — HƏR İKİ TEST CANLI SINANDI: İKİ FƏRZİYYƏ DƏ TƏSDİQLƏNDİ
-- (01.12.2026)
--
-- (1) `86220` raw "Daxilolmalar" vərəqinin H sütununda HEÇ YOXDUR (Ctrl+F
--     ilə mühasib/istifadəçi tərəfindən birbaşa Excel-də yoxlanıldı) —
--     Section JJ-nin fərziyyəsi TAM TƏSDİQLƏNDİ: bu hesab REAL "gələn
--     köçürmə" deyil, texniki/accrual yazılışdır, populyasiyadan XARİC
--     EDİLMƏLİDİR.
--
-- (2) FİZİKİ tərəfdə (kredit sinfi=41) "25019" debet-prefiksli sətirlər
--     121 ƏDƏD çıxdı — Section LL-in (b) nəticəsi: FİZİKİ-nin "ÖLKƏDAXİLİ"
--     cəmi (154/86255,87 ₼) BU sətirlərdən ASILIDIR, demək "25019"
--     istisnası FİZİKİ üçün HƏQİQƏTƏN doğrudur VƏ TOXUNULMAMALIDIR.
--
--     AMMA bu, HÜQUQİ üçün də eyni dərəcədə doğru olduğunu SÜBUT ETMİR —
--     Section KK-nın riyazi sübutu (HÜQUQİ·ÖLKƏDAXİLİ +1/+365 İLƏ
--     HÜQUQİ·BANKDAXİLİ -1/-365-in BİR-BİRİNİ TAM ÖRTMƏSİ) DƏYİŞMƏZ qalır:
--     o TƏK 365₼-lik sətir HÜQUQİ tərəfdə "25019" İSTİSNASINA görə səhvən
--     ÖLKƏDAXİLİ sayılır, Excel-ə görə isə BANKDAXİLİ olmalıdır. Deməli
--     YEKUN FƏRZİYYƏ: "25019" istisnası YALNIZ kredit=FİZİKİ (41) olanda
--     tətbiq olunmalıdır, kredit=HÜQUQİ (38/39/40) olanda YOX (yalnız bare
--     "11" sinfi kifayətdir).
--
-- AŞAĞIDA HƏR İKİ DÜZƏLİŞ TƏTBİQ OLUNARAQ, Section BB-nin TAM 6-sətirlik
-- bölgüsü YENİDƏN HESABLANIR — BÜTÜN 6 gözlənilən dəyərlə (+ ümumi cəmi)
-- bir anda tutuşdurmaq üçün:
SELECT
    CASE
        WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ'
        WHEN SUBSTR(t.kredit,1,2) IN ('38','39','40') THEN 'HÜQUQİ'
    END AS sexs_statusu,
    CASE
        WHEN SUBSTR(t.debet,1,2) = '11'
             OR (SUBSTR(t.debet,1,5) = '25019' AND SUBSTR(t.kredit,1,2) = '41')
            THEN 'BANKDANKƏNAR-ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.debet,1,2) IN ('15','35') OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089')
            THEN 'BANKDANKƏNAR-ÖLKƏXARİCİ'
        ELSE 'BANKDAXİLİ'
    END AS mensei,
    COUNT(*) sayi,
    SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
   AND SUBSTR(t.debet,1,5) <> '86220'
 GROUP BY
    CASE
        WHEN SUBSTR(t.kredit,1,2) = '41' THEN 'FİZİKİ'
        WHEN SUBSTR(t.kredit,1,2) IN ('38','39','40') THEN 'HÜQUQİ'
    END,
    CASE
        WHEN SUBSTR(t.debet,1,2) = '11'
             OR (SUBSTR(t.debet,1,5) = '25019' AND SUBSTR(t.kredit,1,2) = '41')
            THEN 'BANKDANKƏNAR-ÖLKƏDAXİLİ'
        WHEN SUBSTR(t.debet,1,2) IN ('15','35') OR SUBSTR(t.debet,1,5) IN ('35025','45023','45089')
            THEN 'BANKDANKƏNAR-ÖLKƏXARİCİ'
        ELSE 'BANKDAXİLİ'
    END
 ORDER BY 1, 2;
-- Gözlənilən (6 sətir, Section BB-nin İLK şərhindən HƏRFİ köçürülüb):
--   FİZİKİ · BANKDAXİLİ              → sayi=85,  hecm=239 025,95 ₼ (D40/F40)
--   FİZİKİ · BANKDANKƏNAR-ÖLKƏDAXİLİ → sayi=154, hecm=86 255,87 ₼ (D44/F44)
--   FİZİKİ · BANKDANKƏNAR-ÖLKƏXARİCİ → sayi=0,   hecm=0 (D48/F48)
--   HÜQUQİ · BANKDAXİLİ              → sayi=50,  hecm=254 547,86 ₼ (D42/F42)
--   HÜQUQİ · BANKDANKƏNAR-ÖLKƏDAXİLİ → sayi=4,   hecm=67 807,00 ₼ (D46/F46)
--   HÜQUQİ · BANKDANKƏNAR-ÖLKƏXARİCİ → sayi=1,   hecm=28 169,00 ₼ (D50/F50)
--
-- Riyazi yoxlama (düzəlişdən ƏVVƏL, əl ilə): yuxarıdakı 6 sətrin CƏMİ —
-- (85+154+0)+(50+4+1) = 239+55 = **294** — Section BB-nin İLK gözlənilən
-- D34/F34 ümumi cəmi (294/675805,68 ₼) İLƏ DƏQİQ ÜST-ÜSTƏ DÜŞÜR. Yəni
-- D34/F34-ün ÖZÜ artıq 86220-SİZ hesablanıb (mühasibin raw vərəqi onsuz
-- da bu hesabı daşımır) — WHERE-ə `debet<>'86220'` əlavə etməklə BİZİM
-- ÜMUMİ CƏMİMİZ DƏ elə HƏMİN 294/675805,68-ə düşməlidir (DƏYİŞMİR,
-- əvvəlki gözlənilən ədədin ÖZÜ qalır) — bunu da təsdiq üçün aşağıda
-- ayrıca göstərir:
SELECT COUNT(*) sayi, SUM(t.summa_v_nacval) hecm_azn
  FROM odb.arh_dd t
 WHERE t.date_oper BETWEEN TO_DATE('01-10-2026', 'dd-mm-yyyy')
                       AND TO_DATE('31-10-2026', 'dd-mm-yyyy')
   AND SUBSTR(t.kredit,1,2) IN ('38','39','40','41')
   AND SUBSTR(t.debet,1,5) <> '86220';
-- Gözlənilən: sayi=294, hecm_azn=675 805,68 ₼ (D34/F34-ün ÖZÜ, dəyişmir).
-- Uyğun gəlirsə — populyasiya/klassifikasiya məntiqi TAM TƏSDİQLƏNİR,
-- DAXİLOLMA tərəfi üçün kod yazmağa HAZIRIQ.
-- =====================================================================

