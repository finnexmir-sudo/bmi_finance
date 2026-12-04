/* ============================================================================
   ÖS-6.1 — "I" sütunu (aktiv depozit sayı) — Oracle qarşılığı AXTARIŞI
   (YALNIZ-OXU diaqnostika, Oracle-da işlət. Heç nə yazmır.)

   Mənbə şablon ("OVS 6.1" vərəqi) I12/I16 düsturu:
       I12 = COUNTA(Depozit!D:D)-1
       I16 = COUNTA(Depozit!D:D)-1
   "Depozit" vərəqi — mühasibin əl ilə (əvvəllər Progress-dən) çıxardığı,
   HƏR AKTİV DEPOZİTÇİ ÜÇÜN BİR SƏTİR (ADI, FİN, Depozit hesabı, Faiz hesabı,
   Açılma/Bağlanma tarixi, Depozitin məbləği, Depozitin növü, VAL...).

   Fərziyyə (bu sorğu ilə TEST olunur): "Depozit" vərəqinin sətirləri elə
   `odb.licsch`-in Qrup=411/412 (depozit), dövrün sonuna AKTİV (bağlanmayıb)
   sətirlərinin REGNOM üzrə DEDUP edilmiş (hər depozitçi 2 hesab — depozit+
   faiz — daşıyır, D8 düsturunun "/2"-si elə buna görədir) siyahısıdır.

   "Dövrün sonuna aktiv" düsturu — ÖS-6.1-in kredit hissəsində ARTIQ işlək,
   TƏSDİQLƏNMİŞ qayda (Muhasibat_OracleSorgular_OS6.sql-in öz şərhi):
       date_open_licsch <= {D2} AND (date_close_licsch IS NULL OR date_close_licsch > {D2})

   {D1}/{D2} = dövrün 1-ci günü / son günü, dd-mm-yyyy (əl ilə doldur, test üçün).
   ========================================================================== */

-- A) Neçə RAW sətir (hesab, dedup-sız) — D8 düsturunun "/2"-dən ƏVVƏLKİ sayı ilə tutuşdur
select count(*) raw_hesab_sayi
from odb.licsch l
where substr(l.licsch,1,3) in ('411','412')
  and to_date(l.date_open_licsch) <= to_date('&D2','dd-mm-yyyy')
  and (l.date_close_licsch is null or to_date(l.date_close_licsch) > to_date('&D2','dd-mm-yyyy'));

-- B) Neçə AYRI DEPOZİTÇİ (regnom üzrə dedup) — "I" ilə birbaşa tutuşdurulacaq rəqəm
select count(distinct substr(l.licsch,10,6)) depozitci_sayi
from odb.licsch l
where substr(l.licsch,1,3) in ('411','412')
  and to_date(l.date_open_licsch) <= to_date('&D2','dd-mm-yyyy')
  and (l.date_close_licsch is null or to_date(l.date_close_licsch) > to_date('&D2','dd-mm-yyyy'));

-- C) A/B nisbəti — 2-yə yaxın olmalıdır (hər depozitçinin 2 hesabı: depozit+faiz)
--    Əgər 2-dən çox/az çıxırsa, bəzi depozitçilərin 1 və ya 3+ hesabı var demək —
--    "hər depozitçi = 2 hesab" fərziyyəsi part-part doğru olmaya bilər.

-- D) Nümunə sətirlər — "Depozit" vərəqinin köhnə ekran-görüntüsü ilə (ADI/FİN/
--    hesab/tarix) əl ilə tutuşdurmaq üçün (bir neçə real adı/FİN-i yoxlaya bilərsən)
select l.licsch, substr(l.licsch,10,6) regnom_kodu,
       l.date_open_licsch, l.date_close_licsch
from odb.licsch l
where substr(l.licsch,1,3) in ('411','412')
  and to_date(l.date_open_licsch) <= to_date('&D2','dd-mm-yyyy')
  and (l.date_close_licsch is null or to_date(l.date_close_licsch) > to_date('&D2','dd-mm-yyyy'))
order by regnom_kodu;
