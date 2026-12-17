using FinNex.Application.Common.Results;
using FinNex.Application.DTOs.HR.Maas;
using FinNex.Application.Interfaces.HR;
using FinNex.Application.Interfaces.Maas_If;
using FinNex.Domain.Entities.HR;
using FinNex.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinNex.Application.Services.HR
{
    public class YemekVeYolXerciService : IYemekVeYolXerciService
    {
        private readonly IUnitOfWork _uni;
        private readonly IMaasHesablamaService _maasHesablamaService;
        private readonly IMaasParametriService _maasParametriService;

        public YemekVeYolXerciService(IUnitOfWork uni, IMaasHesablamaService maasHesablamaService, IMaasParametriService maasParametriService)
        {
            _uni = uni;
            _maasHesablamaService = maasHesablamaService;
            _maasParametriService = maasParametriService;
        }

        public async Task<(IDictionary<int, decimal> Yemek, IDictionary<int, decimal> Yol)> GetAyMapAsync(int il, int ay)
        {
            var list = await _uni.Repository<YemekVeYolXerci>()
                .Query()
                .Where(x => x.Il == il && x.Ay == ay && !x.Silinib)
                .Select(a => new { a.IsciId, a.YemekMeblegi, a.YolMeblegi })
                .ToListAsync();

            Dictionary<int, decimal> yemekMAp = list.ToDictionary(x => x.IsciId, x => x.YemekMeblegi);
            Dictionary<int, decimal> yolMAp = list.ToDictionary(x => x.IsciId, x => x.YolMeblegi);

            return (yemekMAp, yolMAp);
        }

        public async Task<IList<YemekVeYolXerciSetirDto>> GetSetirlerAsync(int il, int ay)
        {
            //Aktiv isciler
            var isciler = await _uni.Repository<Isci>()
                .Query()
                .Where(a => a.Status == IsciStatus.Aktiv && !a.Silinib)
                .OrderBy(a => a.Sira).ThenBy(a => a.Ad).ThenBy(a => a.Soyad)
                .ToListAsync();

            //Movcud qeydler
            var qeydler = await _uni.Repository<YemekVeYolXerci>()
                .Query()
                .Where(a => a.Il == il && a.Ay == ay && !a.Silinib)
                .ToListAsync();

            var kilidli = await KilidliIsciIdleriniGetirAsync(il, ay);

            return isciler.Select(a =>
            {
                var q = qeydler.FirstOrDefault(x => x.IsciId == a.Id);
                return new YemekVeYolXerciSetirDto
                {
                    Id = a.Id,
                    AdSoyad = $"{a.Ad} {a.Soyad}",
                    YemekMeblegi = q?.YemekMeblegi ?? 0,
                    YolMeblegi = q?.YolMeblegi ?? 0,
                    Kilidli = kilidli.Contains(a.Id),
                };
            }).ToList();
        }

        public async Task<Result<int>> SaxlaAsync(int il, int ay, IList<YemekVeYolXerciSetirDto> setirler)
        {
            if (setirler == null || setirler.Count == 0)
                return Result<int>.Ok(0, "Dəyişiklik olmadı.");

            try
            {
                //Kilidli ISciler
                var kilidli = await KilidliIsciIdleriniGetirAsync(il, ay);

                var repo = _uni.Repository<YemekVeYolXerci>();
                var movcud = await repo.Query()
                    .Where(x => x.Il == il && x.Ay == ay)
                    .ToListAsync();

                int deyisen = 0;

                foreach (var s in setirler)
                {
                    if (s.Id <= 0 || kilidli.Contains(s.Id)) continue;

                    var yemek = s.YemekMeblegi < 0 ? 0 : s.YemekMeblegi;
                    var yol = s.YolMeblegi < 0 ? 0 : s.YolMeblegi;
                    var q = movcud.FirstOrDefault(x => x.IsciId == s.Id);

                    if (yemek == 0 && yol == 0)
                    {
                        if (q != null)
                        {
                            q.Silinib = true;
                            await repo.YenileAsync(q);
                            deyisen++;
                        }
                        continue;
                    }

                    if (q == null)
                    {
                        await repo.YaratAsync(new YemekVeYolXerci
                        {
                            IsciId = s.Id,
                            Il = il,
                            Ay = ay,
                            YolMeblegi = yol,
                            YemekMeblegi = yemek
                        });
                        deyisen++;
                    }
                    else if (q.Silinib)
                    {
                        q.Silinib = false;
                        q.YemekMeblegi = yemek;
                        q.YolMeblegi = yol;
                        await repo.YenileAsync(q);
                        deyisen++;
                    }
                    else if (q.YemekMeblegi != yemek || q.YolMeblegi != yol)
                    {
                        q.YemekMeblegi = yemek;
                        q.YolMeblegi = yol;
                        await repo.YenileAsync(q);
                        deyisen++;
                    }
                }

                await _uni.YaddaSaxlaAsync();
                return Result<int>.Ok(deyisen);
            }
            catch (Exception ex)
            {
                return Result<int>.Fail($"Xəta:{ex.Message}");
            }

        }

        public async Task<YemekXerciHesablamaDto> YemekAzadHesablaAsync(int isciId, int il, int ay, decimal yemekMebleg)
        {
            var ayIsGunu = await _maasHesablamaService.AyIsGunSayiniHesablaAsync(il, ay);
            var ozHesabinaGun = await _maasHesablamaService.OzHesabinaIsGunuSayAsync(isciId, il, ay);
            var xestelikGun = await _maasHesablamaService.XestelikHaqiqiIsGunuSayAsync(isciId, il, ay);
            var mezuniyyetGun = (await _maasHesablamaService.MezuniyyetGunleriniSayGenisAsync(isciId, il, ay)).IsGun;
            var heqiqiIsGun = Math.Max(0, ayIsGunu - (ozHesabinaGun + xestelikGun + mezuniyyetGun));
            var gundelikLimit = await _maasParametriService.NoveGoreGetirAsync(MaasParametrNovu.YemekXerciGundelikAzadMebleg, new DateTime(il, ay, 1));
            var gundelikMebleg = (gundelikLimit.Success && gundelikLimit.Data != null) ? gundelikLimit.Data.Deyer : 5m;

            var ayliqLimit = gundelikMebleg * heqiqiIsGun;
            var azadHisse = Math.Min(yemekMebleg, ayliqLimit);
            var vergiliHisse = Math.Max(0, yemekMebleg - ayliqLimit);

            return new YemekXerciHesablamaDto
            {
                AzadHisse = azadHisse,
                AzadLimit = ayliqLimit,
                IsGunSayi = heqiqiIsGun,
                GundelikLimit = gundelikMebleg,
                VergiliHisse = vergiliHisse

            };
        }
        private async Task<HashSet<int>> KilidliIsciIdleriniGetirAsync(int il, int ay)
        {
            var list = await _uni.Repository<Maas>()
                .Query()
                .Where(x => x.Il == il && x.Ay == ay && !x.Silinib
                && (x.Status == MaasStatus.Tesdiqlendi || x.Status == MaasStatus.Odenildi))
                .Select(a => a.IsciId)
                .ToListAsync();

            return list.ToHashSet();
        }
    }
}
