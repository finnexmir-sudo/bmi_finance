// FinNex.Domain.Entities.Communication/BildirisNovu.cs
namespace FinNex.Domain.Entities.Communication
{
    public enum BildirisNovu
    {
        MezuniyyetMuraciet = 1,
        MezuniyyetTesdiq = 2,
        MezuniyyetImtina = 3,
        EvezediciSorgu = 4,
        EvezediciQebul = 5,
        EvezediciRedd = 6,
        YeniMesaj = 7,
        IcazeMuraciet = 8,
        IcazeTesdiq = 9,
        IcazeImtina = 10,
        TesdiqSorgusu = 11,
        YeniTapshiriq = 12,
        TapshiriqSonTarixYaxinlashir = 13,
        TapshiriqGecikdi = 14,
        TapshiriqTamamlandi = 15,
        YeniGorush = 16,
        GorushXatirlama = 17,
        GorushLegv = 18,
        MuqavileYenilenme = 19,

        // Avans iş axını
        AvansMuraciet = 20,
        AvansTesdiq = 21,
        AvansImtina = 22,

        // Xərc iş axını
        XercMuraciet = 23,
        XercTesdiq = 24,
        XercImtina = 25,
        XercOdenis = 26,

        // Maaş iş axını (işçiyə bildiriş)
        MaasOdenildi = 27,
        MaasReddedildi = 28,

        // Məzuniyyət ödənişi (mühasibə ay sonu axını)
        MezuniyyetOdenisGozleyir = 29,

        // Məzuniyyət ödənişi işçiyə — planlı / icra edildi
        MezuniyyetOdenisPlanlandi = 30,
        MezuniyyetOdenisIcraEdildi = 31,

        // Jeton (Gamification) bildirişləri
        JetonVerildi = 32,
        QaraJetonVerildi = 33,
        JetonRedimTesdiqlendi = 34,
        JetonRedimReddEdildi = 35,

        // Teklif / Boşluq / Şikayət iş axını
        TeklifGonderildi = 36,
        TeklifCavab = 37,

        // Gələn Mail (IMAP — xərici)
        YeniGelenMail = 38,

        // Performans Qiymətləndirmə
        PerformansBasladi = 39,
        PerformansNovbeSobe = 40,
        PerformansNovbeRehber = 41,
        PerformansTamamlandi = 42,

        // İş günü bitdi elanı
        IsGunuBitdi = 43,

        // Erkən çıxış
        TezCixma = 44,

        // Ezamiyyət iş axını
        EzamiyyetMuraciet = 45,
        EzamiyyetTesdiq   = 46,
        EzamiyyetImtina   = 47,

        // İşçi tapşırıqdan imtina etdi (yaradan xəbərdar edilir)
        TapshiriqImtina   = 48,

        // Avtopark — maşın müraciəti iş axını
        MasinMuraciet          = 49,
        MasinTesdiq            = 50,
        MasinImtina            = 51,
        MasinCixis             = 52,   // açar verildi — YALNIZ rəhbər (03.09.2026)
        MasinQayidis           = 53,   // açar geri alındı — işçi + rəhbər
        MasinMuddetXeberdarliq = 54,   // sığorta/baxış/yağ bitməyə yaxınlaşır

        // Daxili Maarifləndirmə — qayda üzrə sual dəsti göndərildi (27.10.2026)
        MarifTesyinatGonderildi = 55,

        // Kassa — gündəlik kurs beyannaməsi təsdiqləndi (28.10.2026)
        KassaKursTesdiqlendi = 56,

        // Avans — mühasib BMI pravodkasını vurub, pul HƏQİQƏTƏN hazırdır
        // (26.11.2026). YEGANƏ avans bildirişidir — istifadəçi qərarı:
        // "iki bildirişə ehtiyac yoxdur, bir bildiriş olsun, o da ən sonda."
        // `Tesdiq` action-u artıq təsdiqdə bildiriş GÖNDƏRMİR (yalnız rədd
        // halında, bax AvansController.Tesdiq) — AvansTesdiq (21) bu axında
        // bir daha işlənmir, köhnə qeydlər üçün saxlanılıb.
        AvansOdenildi = 57,

        // Şikayət PID tərəfindən şöbəyə (və ya şöbənin konkret işçisinə)
        // ünvanlandı (08.12.2026) — alıcının Detail-ə birbaşa keçməsi üçün
        // RedirectUrl daşıyır, yeni Bildiris sahəsi lazım olmadı.
        SikayetUnvanlandi = 58,
    }
}
