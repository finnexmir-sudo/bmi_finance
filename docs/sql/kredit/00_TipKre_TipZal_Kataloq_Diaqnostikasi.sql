-- ══════════════════════════════════════════════════════════════════════════
-- "Kredit növü kodları" sualına cavab üçün — TAM KATALOQ + SÜTUN TİPİ
-- Mənbə: PID_OracleSorgular_GunlukKreditOdenisleri.sql-dəki
--        `odb.tipkre t ... l.tipkredita = t.code(+)` / `odb.tipzal g ...
--        l.tipzaloga = g.code(+)` join-i (CLAUDE.md "Tipzal/tipkre" bölməsi).
-- FinNex kodunda bu iki cədvəlin TƏK sətri belə hardcode EDİLMƏYİB (yalnız
-- `tipzaloga=8` = "Girovsuz" sabiti bilinir) — tam kataloq YALNIZ Oracle-dadır.
-- Sadəcə bunu PL/SQL Developer-də işlət və NƏTİCƏNİ OLDUĞU KİMİ göndər.
-- ══════════════════════════════════════════════════════════════════════════

-- 1) KREDİT NÖVÜ kataloqu — "tipkredita" kodunun AÇIQ adı.
--    Bu, partnyorun 1-ci sualının (kod+ad siyahısı) birbaşa cavabıdır.
select t.code, t.name
  from odb.tipkre t
 order by t.code;

-- 2) GİROV NÖVÜ kataloqu — "guarantor"/zaminlik üçün (bu, tipkre YOX, çox
--    güman tipzal-ın bir sətridir — BMI modeldə "kredit növü" ilə "girov
--    növü" AYRI iki anlayışdır, bax aşağı).
select g.code, g.name
  from odb.tipzal g
 order by g.code;

-- 3) Hər iki kodun HƏQİQİ Oracle tipi/uzunluğu — partnyorun 2-ci sualının
--    (format rəqəmdir/mətndir, maksimum uzunluq) cavabı. "PL/SQL Developer-də
--    rəqəm kimi görünməsi" tək başına NUMBER olduğunu sübut etmir (bax
--    CLAUDE.md "GOAML — reportType VARCHAR2 imiş" hadisəsi) — bunu sözsüz
--    canlı yoxla.
select c.table_name, c.column_name, c.data_type,
       c.data_length, c.data_precision, c.data_scale, c.nullable
  from all_tab_columns c
 where c.owner = 'ODB'
   and ((c.table_name = 'TIPKRE' and c.column_name in ('CODE','NAME'))
     or (c.table_name = 'TIPZAL' and c.column_name in ('CODE','NAME')))
 order by c.table_name, c.column_name;
