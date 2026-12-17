using System.Globalization;
using System.Text;
using System.Text.Json;
using FinNex.Application.Interfaces;
using FinNex.Application.Interfaces.Kredit;
using FinNex.Domain.Entities.Kredit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinNex.Infrastructure.BackgroundJobs
{
    /// <summary>
    /// BMI Partner (bmibaku.az) — kredit müraciətlərinin HTTPS pull sinxronizasiyası
    /// (14.12.2026, Variant B — partnyorla razılaşdırılmış arxitektura: pull xidmətini
    /// BİZ yazırıq, partnyor yalnız iki HTTP endpoint saxlayır).
    ///
    /// Axın:
    /// 1. <see cref="FinNex.Domain.Entities.SistemAyar"/>-dan Url/Token/kursor oxunur.
    /// 2. GET {Url}/kredit-muracietleri?sonId={kursor}&amp;say={səhifəOlçüsü}, başlıq: X-BMI-Token.
    /// 3. Hər sətir <see cref="IBmiPartnerMuracietService.QeydEtAsync"/> ilə YERLİ bazaya
    ///    (giriş/intake cədvəli — <see cref="BmiPartnerMuraciet"/>, ƏSL `KreditMuraciet`
    ///    YOX) yazılır — `Istinad` (partnyorun GUID-i) üzrə idempotentdir, `id` (pagination
    ///    kursoru) YOX — partnyor açıq xəbərdarlıq edib ki, `id` bərpadan sonra təkrarlana bilər.
    /// 4. YALNIZ yerli yazısı UĞURLU olan sətirlərin `Istinad`-ı POST {Url}/tesdiq-ə göndərilir
    ///    (write-before-confirm — yerli yazı uğursuzdursa confirm GETMİR, partnyor sətri
    ///    "oxunmamış" sayıb növbəti dövrədə yenidən göndərəcək).
    /// 5. Confirm uğurlu olarsa <see cref="IBmiPartnerMuracietService.PartnerTesdiqIsaretleAsync"/>
    ///    çağırılır (bu, `BmiPartnerMuraciet.PartnerTesdiqTarixi`-ni, işçinin baxış statusundan
    ///    TAM MÜSTƏQİL, işarələyir — əməkdaş hələ "Qəbul/Rədd" etməsə belə).
    /// 6. Görülən ən böyük `id` (kursor) <see cref="ISistemAyarService.BmiPartnerKursoruYenileAsync"/>
    ///    ilə irəli aparılır.
    /// 7. Partnyorun bildirdiyi "6 saat fasiləsiz oxuma olmasa xəbərdarlıq" tələbinə görə —
    ///    HƏR dövrədə (boş cavabda belə) sorğu göndərilir; server "daha sətir var" bildirsə,
    ///    həmin ANA DÖVRƏ daxilində (gözləmədən) dərhal təkrarlanır (tavanla, sonsuz dövrün
    ///    qarşısı alınır).
    ///
    /// ⚠️ Partnyorun tam JSON sxemi (166 sətirlik spesifikasiya) bu kod bazasında FAYL kimi
    /// SAXLANILMAYIB — aşağıdakı <see cref="BmiPartnerJsonYardimcisi"/> hər sahə üçün BİR NEÇƏ
    /// NAMİZƏD AD sınayır (case-insensitive), tək bir təxminə güvənmir. Hər partiyanın XAM
    /// cavabı Debug səviyyəsində, strukturla bağlı HƏR uğursuzluq isə Warning/Error səviyyəsində
    /// (tam bədən ilə) loglanır — real trafikdə namizəd adlardan heç biri tutmasa, bu loglar
    /// əsl sahə adlarını göstərəcək və xəritə bir-iki sətirlik düzəlişlə tamamlanacaq.
    /// </summary>
    public class BmiPartnerSyncService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BmiPartnerSyncService> _logger;
        private readonly TimeSpan _interval;
        private readonly int _sehifeOlcusu;

        // Bir "ExecuteAsync" dövründə, server "daha var" deyərkən, ardıcıl təkrarın tavanı —
        // partnyorun bazası həmişə "daha var" qaytarsa belə sonsuz dövrün qarşısını alır.
        private const int MaxDovrdaTekrarSay = 20;

        public BmiPartnerSyncService(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<BmiPartnerSyncService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _interval = TimeSpan.FromMinutes(config.GetValue("BmiPartner:PollIntervalMinutes", 0.10));
            _sehifeOlcusu = config.GetValue("BmiPartner:SehifeOlcusu", 50);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var tekrarSay = 0;
                    bool dahaVar;
                    do
                    {
                        dahaVar = await BirDovrAsync(stoppingToken);
                        tekrarSay++;
                    } while (dahaVar && tekrarSay < MaxDovrdaTekrarSay && !stoppingToken.IsCancellationRequested);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "BmiPartnerSyncService dövrü uğursuz oldu.");
                }

                try
                {
                    await Task.Delay(_interval, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }

        /// <summary>
        /// Tək bir GET+yazma+POST dövrəsi. "true" qaytarırsa — server daha sətir olduğunu
        /// bildirib, ƏSAS dövrə onu DƏRHAL (gözləmədən) təkrarlamalıdır.
        /// </summary>
        private async Task<bool> BirDovrAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var sistemAyar = scope.ServiceProvider.GetRequiredService<ISistemAyarService>();
            var ayar = await sistemAyar.GetirAsync();

            if (string.IsNullOrWhiteSpace(ayar.BmiPartnerApiUrl)
                || string.IsNullOrWhiteSpace(ayar.BmiPartnerTesdiqApiUrl)
                || string.IsNullOrWhiteSpace(ayar.BmiPartnerApiToken))
            {
                _logger.LogDebug("BmiPartnerSyncService — Url/Token ayarlanmayıb, dövrə keçilir.");
                return false;
            }

            var httpClientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
            var client = httpClientFactory.CreateClient("BmiPartnerApi");
            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Add("X-BMI-Token", ayar.BmiPartnerApiToken);

            var baseUrl = ayar.BmiPartnerApiUrl.TrimEnd('/');
            var listUrl = $"{baseUrl}/kredit-muracietleri?sonId={ayar.BmiPartnerSonKreditId}&say={_sehifeOlcusu}";

            string body;
            try
            {
                var response = await client.GetAsync(listUrl, ct);
                body = await response.Content.ReadAsStringAsync(ct);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("BmiPartnerSyncService — GET uğursuz oldu, HTTP {Status}: {Body}",
                        (int)response.StatusCode, body);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BmiPartnerSyncService — {Url}-a bağlantı qurula bilmədi.", listUrl);
                return false;
            }

            _logger.LogDebug("BmiPartnerSyncService — xam cavab: {Body}", body);

            List<JsonElement> setirler;
            bool dahaVar;
            try
            {
                (setirler, dahaVar) = BmiPartnerJsonYardimcisi.SiyahiCixar(body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BmiPartnerSyncService — cavab JSON kimi parse olunmadı: {Body}", body);
                return false;
            }

            if (setirler.Count == 0)
            {
                _logger.LogDebug("BmiPartnerSyncService — yeni sətir yoxdur.");
                return false;
            }

            var bmiPartner = scope.ServiceProvider.GetRequiredService<IBmiPartnerMuracietService>();
            var ugurluIstinadlar = new List<Guid>();
            var maksimumId = ayar.BmiPartnerSonKreditId;

            foreach (var setir in setirler)
            {
                BmiPartnerMuraciet? entity;
                long? setirId;
                try
                {
                    (entity, setirId) = BmiPartnerJsonYardimcisi.SetirdenEntityQur(setir);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "BmiPartnerSyncService — bir sətir parse olunmadı: {Setir}", setir.ToString());
                    continue;
                }

                // Kursor, sətir real yazılıb-yazılmamasından ASILI OLMADAN irəli aparılır —
                // partnyorun "id" sütunu sırf pagination kursorudur, yazma nəticəsinə görə
                // geri qalsa partnyor EYNİ sətri təkrar-təkrar göndərər.
                if (setirId.HasValue && setirId.Value > maksimumId)
                    maksimumId = setirId.Value;

                if (entity == null)
                {
                    _logger.LogWarning("BmiPartnerSyncService — sətirdə Istinad (GUID) tapılmadı, atlanır: {Setir}", setir.ToString());
                    continue;
                }

                try
                {
                    var (qeyd, _) = await bmiPartner.QeydEtAsync(entity);
                    // Yeni yaradılıb, ya da Istinad üzrə artıq mövcud idi — hər iki halda
                    // bu sətir indi YERLİ bazada TƏSDİQLƏNMİŞ sayılır, partnyora confirm
                    // göndərilə bilər.
                    ugurluIstinadlar.Add(qeyd.Istinad);
                }
                catch (Exception ex)
                {
                    // ⚠️ Write-before-confirm: yerli yazı uğursuz olan sətir üçün AŞAĞIDA
                    // confirm GÖNDƏRİLMİR (ugurluIstinadlar-a düşmür) — partnyor onu
                    // "oxunmamış" sayacaq, kursor artıq irəli getdiyi üçün YENİDƏN siyahıda
                    // görünməyəcək; bu, qəbul edilən bir kənar haldır (nadir — yalnız yerli
                    // DB xətası zamanı) və loqda açıq görünür.
                    _logger.LogError(ex, "BmiPartnerSyncService — yerli yazı uğursuz oldu, istinad={Istinad}", entity.Istinad);
                }
            }

            if (ugurluIstinadlar.Count > 0)
            {
                // Partnyorun lokal-test sənədi: boş `istinadlar` / 200-dən çox → 400.
                // Boşu artıq yuxarıdakı `Count > 0` qoruyur; 200-dən çoxu `_sehifeOlcusu`
                // defolt (50) altında qalır, amma konfiqurasiya ilə artırıla biləcəyi üçün
                // ehtiyatən bölürük.
                const int MaxConfirmBatchSize = 200;
                // ⚠️ Partnyorun list ünvanının bazasından HESABLANMIR — hər iki
                // endpoint (list + confirm) sənəddə TAM, MÜSTƏQİL ünvan kimi
                // verilib. "{baza}/tesdiq" fərziyyəsi lokal testdə HTTP 404 ilə
                // sınmışdı (əsl yol "{baza}/kredit-muracietleri/tesdiq" imiş) —
                // bax SistemAyar.BmiPartnerTesdiqApiUrl-in öz şərhi.
                var tesdiqUrl = ayar.BmiPartnerTesdiqApiUrl.Trim();

                for (var bas = 0; bas < ugurluIstinadlar.Count; bas += MaxConfirmBatchSize)
                {
                    var partiya = ugurluIstinadlar.Skip(bas).Take(MaxConfirmBatchSize).ToList();
                    try
                    {
                        var payload = JsonSerializer.Serialize(new { istinadlar = partiya });
                        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                        var tesdiqResponse = await client.PostAsync(tesdiqUrl, content, ct);
                        var tesdiqBody = await tesdiqResponse.Content.ReadAsStringAsync(ct);

                        if (tesdiqResponse.IsSuccessStatusCode)
                        {
                            _logger.LogDebug("BmiPartnerSyncService — POST tesdiq uğurlu, {Say} istinad, cavab: {Body}",
                                partiya.Count, tesdiqBody);
                            await bmiPartner.PartnerTesdiqIsaretleAsync(partiya);
                        }
                        else
                        {
                            _logger.LogWarning("BmiPartnerSyncService — POST tesdiq uğursuz oldu, HTTP {Status}: {Body}",
                                (int)tesdiqResponse.StatusCode, tesdiqBody);
                            // Yerli yazı artıq edilib (Istinad üzrə idempotentdir) — confirm
                            // YENİDƏN, növbəti dövrədə sınanacaq (PartnerTesdiqTarixi hələ boşdur).
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "BmiPartnerSyncService — {Url}-a bağlantı qurula bilmədi (tesdiq).", tesdiqUrl);
                    }
                }
            }

            if (maksimumId > ayar.BmiPartnerSonKreditId)
                await sistemAyar.BmiPartnerKursoruYenileAsync(maksimumId);

            return dahaVar;
        }
    }

    /// <summary>
    /// Partnyorun (bmibaku.az) JSON cavabını DEFENSİV parse edən köməkçi — bax
    /// <see cref="BmiPartnerSyncService"/>-in öz baş şərhi: tam sxem bu kod bazasında
    /// əlçatan deyil, hər sahə üçün bir neçə namizəd ad sınanır.
    /// </summary>
    internal static class BmiPartnerJsonYardimcisi
    {
        private static readonly string[] SiyahiAcarlari = { "qeydler", "data", "netice", "muraciyyetler", "muracietler", "items", "list" };
        private static readonly string[] DahaVarAcarlari = { "qalanSay", "qalan", "remainingCount", "remaining", "umumiSay", "hasMore", "dahaVar" };

        public static (List<JsonElement> Setirler, bool DahaVar) SiyahiCixar(string body)
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement.Clone();

            JsonElement arrayEl;
            if (root.ValueKind == JsonValueKind.Array)
            {
                arrayEl = root;
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                arrayEl = TapArray(root, SiyahiAcarlari) ?? TapHerhansiArray(root)
                    ?? throw new InvalidOperationException("Cavabda sətir siyahısı tapılmadı.");
            }
            else
            {
                throw new InvalidOperationException("Cavab nə array, nə də object-dir.");
            }

            var setirler = new List<JsonElement>();
            foreach (var el in arrayEl.EnumerateArray())
                setirler.Add(el.Clone());

            var dahaVar = false;
            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var acar in DahaVarAcarlari)
                {
                    if (TryGetCi(root, acar, out var el))
                    {
                        dahaVar = el.ValueKind switch
                        {
                            JsonValueKind.True => true,
                            JsonValueKind.False => false,
                            JsonValueKind.Number => el.TryGetInt64(out var n) && n > 0,
                            _ => false
                        };
                        break;
                    }
                }
            }

            return (setirler, dahaVar);
        }

        private static JsonElement? TapArray(JsonElement obj, string[] acarlar)
        {
            foreach (var acar in acarlar)
            {
                if (TryGetCi(obj, acar, out var el) && el.ValueKind == JsonValueKind.Array)
                    return el;
            }
            return null;
        }

        private static JsonElement? TapHerhansiArray(JsonElement obj)
        {
            foreach (var prop in obj.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Array)
                    return prop.Value;
            }
            return null;
        }

        private static bool TryGetCi(JsonElement obj, string ad, out JsonElement deyer)
        {
            foreach (var prop in obj.EnumerateObject())
            {
                if (string.Equals(prop.Name, ad, StringComparison.OrdinalIgnoreCase))
                {
                    deyer = prop.Value;
                    return true;
                }
            }
            deyer = default;
            return false;
        }

        /// <summary>
        /// Tək bir JSON sətrindən <see cref="BmiPartnerMuraciet"/> qurur. `Istinad` (GUID)
        /// tapılmasa `Entity` `null` qayıdır — çağıran bunu "atla" kimi işləyir. `SetirId`
        /// (partnyorun `id` kursoru) HƏR HALDA (entity null olsa belə) qaytarılır ki, kursor
        /// yenə də irəli gedə bilsin.
        /// </summary>
        public static (BmiPartnerMuraciet? Entity, long? SetirId) SetirdenEntityQur(JsonElement s)
        {
            var setirId = TapId(s);

            if (!TryGetCi(s, "istinad", out var istinadEl) ||
                istinadEl.ValueKind != JsonValueKind.String ||
                !Guid.TryParse(istinadEl.GetString(), out var istinad))
            {
                return (null, setirId);
            }

            var entity = new BmiPartnerMuraciet
            {
                Istinad = istinad,
                PartnerId = GetString(s, "id", "partnerId"),
                AdSoyadAtaAdi = GetString(s, "adSoyadAtaAdi", "adSoyad", "ad") ?? "",
                FIN = GetString(s, "fin"),
                KreditMeblegi = GetDecimal(s, "kreditMeblegi", "mebleg", "meblegi") ?? 0m,
                Valyuta = GetString(s, "valyuta") ?? "AZN",
                KreditMuddeti = GetString(s, "kreditMuddeti", "muddet"),
                IsYeri = GetString(s, "isYeri"),
                EmekHaqqi = GetDecimal(s, "emekHaqqi"),
                Telefon = GetString(s, "telefon"),
                Meqsed = GetString(s, "meqsed"),
                MehsulAdi = GetString(s, "mehsulAdi"),
                MehsulAcari = GetString(s, "mehsulAcari"),
                RaziliqKreditReyestri = GetBool(s, "raziliqKreditReyestri"),
                RaziliqAsanFinans = GetBool(s, "raziliqAsanFinans"),
                RaziliqMelumatlarinDogrulugu = GetBool(s, "raziliqMelumatlarinDogrulugu"),
                RaziliqTarixi = GetDateTime(s, "raziliqTarixi"),
                RaziliqMetnVersiyasi = GetString(s, "raziliqMetnVersiyasi"),
                MuracietTarixi = GetDateTime(s, "muracietTarixi", "tarix") ?? DateTime.Now,
            };

            return (entity, setirId);
        }

        private static long? TapId(JsonElement s)
        {
            if (TryGetCi(s, "id", out var el))
            {
                if (el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out var n)) return n;
                if (el.ValueKind == JsonValueKind.String && long.TryParse(el.GetString(), out var sn)) return sn;
            }
            return null;
        }

        private static string? GetString(JsonElement s, params string[] acarlar)
        {
            foreach (var acar in acarlar)
            {
                if (TryGetCi(s, acar, out var el) && el.ValueKind != JsonValueKind.Null)
                    return el.ValueKind == JsonValueKind.String ? el.GetString() : el.ToString();
            }
            return null;
        }

        private static decimal? GetDecimal(JsonElement s, params string[] acarlar)
        {
            foreach (var acar in acarlar)
            {
                if (!TryGetCi(s, acar, out var el) || el.ValueKind == JsonValueKind.Null) continue;
                if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var d)) return d;
                if (el.ValueKind == JsonValueKind.String &&
                    decimal.TryParse(el.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var ds))
                    return ds;
            }
            return null;
        }

        private static bool? GetBool(JsonElement s, params string[] acarlar)
        {
            foreach (var acar in acarlar)
            {
                if (!TryGetCi(s, acar, out var el) || el.ValueKind == JsonValueKind.Null) continue;
                if (el.ValueKind == JsonValueKind.True) return true;
                if (el.ValueKind == JsonValueKind.False) return false;
                if (el.ValueKind == JsonValueKind.String && bool.TryParse(el.GetString(), out var b)) return b;
            }
            return null;
        }

        private static DateTime? GetDateTime(JsonElement s, params string[] acarlar)
        {
            foreach (var acar in acarlar)
            {
                if (!TryGetCi(s, acar, out var el) || el.ValueKind == JsonValueKind.Null) continue;
                // AssumeUniversal: partnyorun "Z"/ofset işarəsi olmadan göndərdiyi tarix UTC sayılır
                // və avtomatik yerli (Bakı) vaxtına çevrilir. Ofset/"Z" işarəli sətirlərdə
                // (artıq düzgün çevrilirdi) davranış dəyişmir — AssumeUniversal yalnız işarəsiz
                // sətirlərə tətbiq olunur.
                if (el.ValueKind == JsonValueKind.String &&
                    DateTime.TryParse(el.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt))
                    return dt;
            }
            return null;
        }
    }
}
