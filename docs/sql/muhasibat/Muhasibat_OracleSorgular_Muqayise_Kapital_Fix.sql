/* ============================================================================
   "Muhasibat — Balans muqayise" sorğusu — KÖHNƏ 44/45→kapital qaydasını düzəlt
   ----------------------------------------------------------------------------
   Kök səbəb: bu sorğu OracleSorgular cədvəlində DATA kimi saxlanılır, kodun
   Tesnif() funksiyasından TAM MÜSTƏQİLDİR. dd493f58-də C#-da düzəldilən
   «44/45 → kapital YOX, öhdəlik» qaydası bu SQL mətninə HEÇ VAXT köçürülməyib.
   Nəticə: bugünkü (canlı Tesnif()) rəqəmlər düzgündür, amma "dünənlə müqayisə"
   (bu sorğudan gələn) köhnə qaydanı işlədir — Öhdəlik/Kapital dəyişmə sütunları
   səhv çıxır (Aktiv dəyişməsi düzgün qalır, çünki aktiv tərəfə toxunulmayıb).

   Bir dəfə işlət. Əvvəl SELECT ilə köhnə mətni göstərir, sonra UPDATE edir,
   sonda yoxlayır. Təkrar işlətsən zərərsizdir (artıq düzəlmişsə heç nə dəyişmir).
   ============================================================================ */
SET NOCOUNT ON;
BEGIN TRY
BEGIN TRAN;

/* 0) Əvvəlcə NƏ dəyişəcəyini gör */
SELECT SorguAdi, SorguMetni AS KohneMetn
FROM   OracleSorgular
WHERE  SorguAdi = N'Muhasibat — Balans muqayise'
  AND  ISNULL(Silinib,0) = 0;

/* 1) Öhdəlik qolu — 44/45 istisnasını götür (indi bütün 30-49 öhdəlikdir) */
UPDATE OracleSorgular
SET    SorguMetni = REPLACE(SorguMetni,
       N'substr(ar.licsch,1,1) in (''3'',''4'') and substr(ar.licsch,1,2) not in (''44'',''45'')',
       N'substr(ar.licsch,1,1) in (''3'',''4'')')
WHERE  SorguAdi = N'Muhasibat — Balans muqayise'
  AND  ISNULL(Silinib,0) = 0;

/* 2) Kapital qolu — 44/45 çıxarılır, YALNIZ prefiks >= '50' qalır */
UPDATE OracleSorgular
SET    SorguMetni = REPLACE(SorguMetni,
       N'substr(ar.licsch,1,2) in (''44'',''45'') or substr(ar.licsch,1,1)=''5''',
       N'substr(ar.licsch,1,2) >= ''50''')
WHERE  SorguAdi = N'Muhasibat — Balans muqayise'
  AND  ISNULL(Silinib,0) = 0;

COMMIT TRAN;

/* 3) Yoxla — "KÖHNƏ QALIB" görünərsə, mətn format fərqlidir, mənə göstər */
SELECT SorguAdi,
       CASE WHEN SorguMetni LIKE '%44%45%' OR SorguMetni LIKE '%not in (''44''%'
            THEN N'⚠ KÖHNƏ QALIB — mətni mənə göstər' ELSE N'✓ DÜZƏLDİ' END AS veziyyet,
       SorguMetni AS YeniMetn
FROM   OracleSorgular
WHERE  SorguAdi = N'Muhasibat — Balans muqayise'
  AND  ISNULL(Silinib,0) = 0;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    PRINT N'XƏTA: ' + ERROR_MESSAGE();
    THROW;
END CATCH
