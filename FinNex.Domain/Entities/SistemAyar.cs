namespace FinNex.Domain.Entities;

public class SistemAyar
{
    public int Id { get; set; }

    // Kredit IMAP ayarları
    public string KreditImapServer   { get; set; } = "imap.titan.email";
    public int    KreditImapPort     { get; set; } = 993;
    public string KreditImapEmail    { get; set; } = "";
    public string KreditImapPassword { get; set; } = "";

    // PİD toplu SMS
    public int? PidTopluSmsOracleSorguId  { get; set; }
    public int? PidOdenisGunuSorguId      { get; set; }
    public int? PidZaminlerSorguId        { get; set; }

    // PİD Məhkəmə İşləri — Oracle sorğusu (qeydiyyat № ilə tək kredit axtarışı, &nomre)
    public int? PidMehkemeSorguId         { get; set; }

    // PİD Məhkəmə İşləri — tam siyahı sorğusu (parametrsiz, bütün problemli kreditlər + zaminlər)
    public int? PidMehkemeSiyahiSorguId   { get; set; }

    // BMI Partner API (bmibaku.az) — kredit müraciətlərinin pull-sinxronizasiyası.
    // BmiPartnerSonKreditId = partnyorun "sonId"-si (kursor) — hər sorğudan sonra
    // irəli aparılır ki, növbəti sorğu elə ordan davam etsin.
    //
    // ⚠️ 14.12.2026 — partnyorun sənədi "{baza}/tesdiq" kimi bir qaydaya görə
    // YOX, HƏR İKİ endpoint-i (list + confirm) TAM, MÜSTƏQİL ünvan kimi verir.
    // Lokal test bunu real həyatda sübut etdi: baza ünvandan hesablanmış
    // "{baza}/tesdiq" HTTP 404 qaytardı, əsl yol "{baza}/kredit-muracietleri/
    // tesdiq" imiş. Ona görə confirm ünvanı BURADA, AYRI, tam URL kimi
    // saxlanılır — baza ünvandan HEÇ VAXT hesablanmır (partnyorun öz
    // məsləhəti: canlıya keçəndə yalnız bu iki sətir dəyişsin, yol
    // fərziyyəsi bir daha kodda sərt yazılmasın).
    public string BmiPartnerApiUrl        { get; set; } = "https://bmibaku.az/api";
    public string BmiPartnerTesdiqApiUrl  { get; set; } = "https://bmibaku.az/api/kredit-muracietleri/tesdiq";
    public string BmiPartnerApiToken      { get; set; } = "";
    public long   BmiPartnerSonKreditId   { get; set; } = 0;
}
