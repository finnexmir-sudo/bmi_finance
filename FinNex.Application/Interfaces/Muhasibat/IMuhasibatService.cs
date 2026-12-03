using FinNex.Application.DTOs.Muhasibat;

namespace FinNex.Application.Interfaces.Muhasibat;

public interface IMuhasibatService
{
    // Günlük İcmal (executive) — bütün bölmələrin əsas göstəriciləri bir səhifədə.
    Task<MuhasibatIcmalDto> GunlukIcmalAsync(DateTime? tarix = null);

    // Balans İcmalı — verilmiş tarixə (default: dünən / son iş günü).
    Task<MuhasibatBalansDto> BalansAsync(DateTime? tarix = null);

    // Depozitlər — portfel, TOP-10, valyuta bölgüsü.
    Task<MuhasibatDepozitDto> DepozitAsync(DateTime? tarix = null);

    // Kredit portfeli — cari vəziyyət (tip/təyinat/valyuta/gecikmə bölgüsü, NPL).
    Task<MuhasibatKreditDto> KreditPortfelAsync(DateTime? tarix = null);

    // Mənfəət/Zərər (P&L) — tarix aralığında gəlir/xərc, NII, NIM, Cost/Income.
    Task<MuhasibatMenfeetDto> MenfeetAsync(DateTime? bas = null, DateTime? son = null);

    // Kredit Pul Axını (Maturity Ladder) — gözlənilən ödənişlər müddət qutularında.
    Task<MuhasibatMaturityDto> MaturityAsync(DateTime? tarix = null);

    // Kredit Keyfiyyəti & Ehtiyat — təsnifat, ehtiyat örtüyü, girov/LTV, restrukt.
    Task<MuhasibatKeyfiyyetDto> KreditKeyfiyyetAsync(DateTime? tarix = null);

    // Yerləşdirilmiş vəsaitlər — bank yerləşdirmələri (arh_licsch_rs): kontragent/valyuta/faiz/müddət.
    Task<MuhasibatYerlesdirmeDto> YerlesdirmeAsync(DateTime? tarix = null);

    // IFRS 9 ECL — roll-rate stage-keçid modeli (Excel metodologiyasının proqram versiyası).
    // Cari portfelə (arh_licschkre) tarixi risk faizini tətbiq edib gözlənilən kredit itkisini hesablayır.
    Task<MuhasibatIfrs9Dto> Ifrs9EclAsync(DateTime? tarix = null);

    // AMB MHBS 9 — Cədvəl A1: IFRS 9 ECL nəticəsini AMB kredit-növü kateqoriyalarına aqreqasiya edir.
    Task<MuhasibatAmbA1Dto> AmbA1Async(DateTime? tarix = null);

    // AMB MHBS 9 — Cədvəl A1.1: kredit qalığının mərhələlərarası dəyişməsi (roll-forward,
    // dövr əvvəli → dövr sonu snapshot müqayisəsi).
    Task<MuhasibatAmbA1_1Dto> AmbA1_1Async(DateTime? tarix = null);

    // IFRS 9 iş kağızları (audit izi): tarixi keçid matrisi + risk faizləri + cari portfel + nəticə.
    // "Bu rəqəmə necə gəlindi?" sualına addım-addım cavab (auditor/müfəttiş üçün).
    Task<MuhasibatIfrs9AuditDto> Ifrs9IsKagizlariAsync(DateTime? tarix = null);

    // IFRS 9 floor parametrləri (mənzil güzəşti + mərhələ floor-ları) — oxu/yaz (DMS JSON).
    Task<Ifrs9ParametrDto> Ifrs9ParametrleriAsync();
    Task Ifrs9ParametrYazAsync(Ifrs9ParametrDto p);

    // Likvidlik — likvid aktivlər + sadə likvidlik nisbətləri.
    Task<MuhasibatLikvidlikDto> LikvidlikAsync(DateTime? tarix = null);

    // Valyuta əməliyyatları — tarix aralığında alış/satış, spred, açıq mövqe.
    Task<MuhasibatValyutaDto> ValyutaAsync(DateTime? bas = null, DateTime? son = null);

    // Rezident / qeyri-rezident — hesab qalıqlarının rezidentlik bölgüsü.
    Task<MuhasibatRezidentDto> RezidentAsync(DateTime? tarix = null);

    // Forma 0250 — General Ledger (CBAR). KOD üzrə qalıq/dövriyyə hesabatı, dövr aralığında
    // (balanslı hesablar + balansdankənar, aylıq AMB təqdimatı — 18.11.2026).
    Task<MuhasibatForma0250Dto> Forma0250Async(DateTime bas, DateTime son);

    // ÖS-6.1 (AMB "Ödəniş Statistikası" Əlavə 6.1) — müştəri hesabları haqqında statistik
    // hesabat (hesab sayı + hesab sahiblərinin sayı, il/ay üzrə, licsch-dən — 18.11.2026).
    Task<MuhasibatOs61Dto> Os61Async(int il, int ay);

    // ÖS-6.2 (AMB "Ödəniş Statistikası" Əlavə 6.2) — statistik vahidin müştəri
    // hesablarından köçürmələr və daxilolmalar haqqında statistik hesabat (il/ay üzrə,
    // odb.arh_dd-dən — 01.12.2026, köçürmə/daxilolma populyasiyaları canlı Oracle ilə
    // bir aylıq (2026-10) real nümunədə mühasib tərəfindən təsdiqlənib — bax
    // docs/sql/muhasibat/98_Os62_Diaqnostika.sql).
    Task<MuhasibatOs62Dto> Os62Async(int il, int ay);

    // Drill-down — bir kart/sətrin arxasındakı hesab (sətir) detalı.
    // sahe: balans / balans-valyuta / balans-menfeet / likvidlik / depozit / kredit / valyuta / rezident.
    // Cem müvafiq kartdakı rəqəmlə üst-üstə düşür (eyni sorğu + eyni təsnifat).
    Task<MuhasibatDetalDto> DetalAsync(string sahe, string madde,
        DateTime? tarix = null, DateTime? bas = null, DateTime? son = null);
    //Iri qaliqli musterilerin top siyahisi,AZN ekvivalenti uzre
    Task<List<IriEmanetciSatirDto>> IriEmanetciTopAsync(DateTime tarix);
}
