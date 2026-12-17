using FinNex.Application.Common.Results;
using FinNex.Application.DTOs.HR.Maas;

namespace FinNex.Application.Interfaces.HR
{
    public interface IYemekVeYolXerciService
    {
        /// Seçilmiş ay üçün bütün aktiv işçilərin sətirlərini qaytarır (giriş səhifəsi üçün).
        Task<IList<YemekVeYolXerciSetirDto>> GetSetirlerAsync(int il, int ay);

        /// Bir neçə sətrin Yemək/Yol məbləğlərini upsert edir. Hər ikisi 0 olduqda
        /// mövcud qeyd soft-delete olunur (Bonus-un eyni qaydası).
        Task<Result<int>> SaxlaAsync(int il, int ay, IList<YemekVeYolXerciSetirDto> setirler);

        /// Seçilmiş ay üçün IsciId → (Yemek, Yol) cütlüklərini qaytarır.
        /// FerdiHesabla/TopluHesabla pre-fill üçün.
        Task<(IDictionary<int, decimal> Yemek, IDictionary<int, decimal> Yol)> GetAyMapAsync(int il, int ay);

        /// Verilmiş işçi/ay üçün Yemək xərcinin azad/vergili bölgüsünü hesablayır
        /// (işlənmiş gün sayı × gündəlik limit). Yol xərci üçün bölgü lazım deyil —
        /// o, həmişə tam vergili/DSMF-lidir, FerdiHesabla GetAyMapAsync-dən aldığı
        /// dəyəri birbaşa işlədə bilər.
        Task<YemekXerciHesablamaDto> YemekAzadHesablaAsync(int isciId, int il, int ay, decimal yemekMebleg);

    }
}
