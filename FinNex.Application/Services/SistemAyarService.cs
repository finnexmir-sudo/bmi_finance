using FinNex.Application.Interfaces;
using FinNex.DataAccess.Contexts;
using FinNex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinNex.Application.Services;

public class SistemAyarService : ISistemAyarService
{
    private readonly AppDbContext _db;

    public SistemAyarService(AppDbContext db) => _db = db;

    public async Task<SistemAyar> GetirAsync()
        => await _db.SistemAyarlari.AsNoTracking().FirstOrDefaultAsync()
           ?? new SistemAyar();

    public async Task BmiPartnerKursoruYenileAsync(long sonKreditId)
    {
        var ayar = await _db.SistemAyarlari.FirstOrDefaultAsync();
        if (ayar == null) return; // sətir yoxdursa (migration hələ işləməyib) sakitcə keç

        ayar.BmiPartnerSonKreditId = sonKreditId;
        await _db.SaveChangesAsync();
    }
}
