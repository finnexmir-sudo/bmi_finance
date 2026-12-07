using FinNex.Application.DTOs.Sikayet;

namespace FinNex.Application.Interfaces.Pid;

public interface ISikayetService
{
    // Yaratma — birbaşa (telefon/şəxsən/məktub) və ya Tapşırıqdan ("Bu tapşırıqdan Şikayət yarat")
    // SikayetYaratDto.TapshiriqId doldurulubsa, Sikayet.TapshiriqId ora bağlanır
    Task<int> YaratAsync(SikayetYaratDto dto, int isciId);

    // PID üçün filtrlənə bilən siyahı (status/kanal/tarix/departament) — eyni metod
    // şöbə üçün DƏ işlədilir, controller filtr DTO-nu rola görə qurur (məs. DepartamentId=öz şöbəsi)
    Task<IList<SikayetListDto>> HamisiniGetirAsync(SikayetFiltrDto? filtr = null);

    Task<SikayetDetailDto?> IdIleGetirAsync(int id);

    // PID sidebar-ı üçün — hələ Status=Yeni olan (baxılmamış) şikayət sayı
    Task<int> YeniSayAsync();

    // PID-in ÜNVANLAMA addımı — Status Yeni → Unvanlandi, Departament təyin olunur
    Task<bool> UnvanlaAsync(SikayetUnvanlaDto dto, int isciId);

    // Şöbənin NƏTİCƏ addımı — Status Unvanlandi/Baxilir → Neticelendi/Redd
    Task<bool> NeticeYazAsync(SikayetNeticeDto dto, int isciId);

    // PID — yalnız hələ ünvanlanmamış (Yeni) şikayəti redaktə edə bilər
    Task<bool> YenileAsync(SikayetEditDto dto, int isciId);

    Task<bool> SilAsync(int id, int isciId);

    // Sənəd idarəetməsi — fayl ARTIQ C:\FinNex_DMS\sikayetler\-ə yazılıb,
    // dto.FaylAdi/FaylYolu doldurulmuş gəlir, bu metod YALNIZ DB sətrini yaradır
    // (faylın özünü diskə yazmaq Controller-in işidir, "Fayl Yükləmə" qaydasına görə)
    Task<int> SenedYukleAsync(int sikayetId, SikayetSenedDto dto, int isciId);
    Task<IList<SikayetSenedDto>> SenedleriGetirAsync(int sikayetId);
    Task<bool> SenedSilAsync(int senedId, int isciId);
    // Şöbə işçisi — ÖZ departamentinin (aktiv təyinatına görə) şikayətləri
    Task<IList<SikayetListDto>> MeninSobemAsync(int isciId);
}