
using FinNex.Application.DTOs.HR.Mezuniyyet;
using FinNex.Application.Interfaces;
using FinNex.Application.Interfaces.AI;
using FinNex.Application.Interfaces.Communication;
using FinNex.Application.Services.AI;
using FinNex.Application.Services.Communication;
using FinNex.Application.Interfaces.HR;
using FinNex.Application.Interfaces.Maas_If;
using FinNex.Application.Interfaces.PR_Odenis_Tapsirigi;
using FinNex.Application.Interfaces.SenedDovriyyesi;
using FinNex.Application.Interfaces.Structur;
using FinNex.Application.Services;
using FinNex.Application.Interfaces.Kredit;
using FinNex.Application.Interfaces.Kassa;
using FinNex.Application.Services.Kassa;
using FinNex.Application.Interfaces.Dsmf;
using FinNex.Application.Services.Dsmf;
using FinNex.Application.Services.Communication;
using FinNex.Application.Services.HR;
using FinNex.Application.Services.Kredit;
using FinNex.Application.Services.PR_Odenis_Tapsirigi;
using FinNex.Application.Services.SenedDovriyyesi;
using FinNex.Application.Services.Structur;
using FinNex.Application.Services.Structure;
using FinNex.DataAccess.Repositories;
using FinNex.DataAccess.UnitOfWorks;
using FinNex.Domain.Entities.HR;
using FinNex.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using FinNex.Application.Interfaces.Pid;
using FinNex.Application.Services.Pid;

namespace FinNex.Application;

public static class ServiceRegistration // Class mütəq mütəq static olmalıdır
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IBankService, BankService>();
        services.AddScoped<IBankHesabiService, BankHesabiService>();
        services.AddScoped<IMusteriService, MusteriService>();
        services.AddScoped<IMusteriHesabiService, MusteriHesabiService>();
        services.AddScoped<IOdenisTapsirigiService, OdenisTapsirigiService>();
        services.AddScoped<IOdenisTapsirigiNomreService, OdenisTapsirigiNomreService>();
        services.AddScoped<IValyutaService, ValyutaService>();
        services.AddScoped<IUserDepartmentService, UserDepartmentService>();
        services.AddScoped<IDepartmentService, DepartmentService>();


        // AutoMapper: profil assembly scan
        //services.AddAutoMapper(typeof(SenedDovriyyesiProfile).Assembly);

        // Sened dovriyyesi
        services.AddScoped<ISenedService, SenedService>();
        services.AddScoped<ISenedNovuService, SenedNovuService>();
        services.AddScoped<ISenedDovriyyesiIstifadeciIcazesiService, SenedDovriyyesiIstifadeciIcazesiService>();

        services.AddScoped<IOdenisTapsirigiNomreService, OdenisTapsirigiNomreService>();

        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<ISenedSablonService, SenedSablonService>();

        // Storage
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        // DataAccess registration
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepositoryAsync<>), typeof(EfRepositoryAsync<>));


        // AutoMapper üçün aşağıdakı düzəlişə bax
        //services.AddAutoMapper(typeof(Mapping));
        services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

        services.AddScoped<IIsciService, IsciService>();
        services.AddScoped<FinNex.Application.Interfaces.HR.IIsciImtiyazService, FinNex.Application.Services.HR.IsciImtiyazService>();
        services.AddScoped<FinNex.Application.Interfaces.HR.IIcraciNoService, FinNex.Application.Services.HR.IcraciNoService>();
        services.AddScoped<FinNex.Application.Interfaces.Mektub.IDaxilMektubService, FinNex.Application.Services.Mektub.DaxilMektubService>();
        services.AddScoped<FinNex.Application.Interfaces.Mektub.IXaricMektubService, FinNex.Application.Services.Mektub.XaricMektubService>();
        services.AddScoped<FinNex.Application.Interfaces.Mektub.IMektubImportService, FinNex.Application.Services.Mektub.MektubImportService>();
        services.AddScoped<FinNex.Application.Interfaces.Hevale.IGedenHevaleService, FinNex.Application.Services.Hevale.GedenHevaleService>();

        // Səhifə təlimatları — «?» düyməsi və /Yardim indeksi (27.08.2026).
        // Mətn bazadadır; admin onu sistemdən redaktə edir, deploy lazım deyil.
        services.AddScoped<FinNex.Application.Interfaces.Yardim.ISehifeYardimiService,
                           FinNex.Application.Services.Yardim.SehifeYardimiService>();
        services.AddScoped<FinNex.Application.Interfaces.Hevale.IGelenHevaleService, FinNex.Application.Services.Hevale.GelenHevaleService>();
        services.AddScoped<FinNex.Application.Interfaces.Hevale.IHevaleImportService, FinNex.Application.Services.Hevale.HevaleImportService>();
        services.AddScoped<FinNex.Application.Interfaces.Kurval.IBmiValyutaService, FinNex.Application.Services.Kurval.BmiValyutaService>();
        services.AddScoped<FinNex.Application.Interfaces.Countrycode.IBmiOlkeService, FinNex.Application.Services.Countrycode.BmiOlkeService>();
        // VM 98.2.1 — işçi kreditləri üzrə hesabi gəlirin bazar dərəcəsi
        services.AddScoped<FinNex.Application.Interfaces.Kredit.IKreditFaizDerecesiService, FinNex.Application.Services.Kredit.KreditFaizDerecesiService>();
        // VM 98.2.1 — hesabi gəlirin özünün hesablanması (Oracle: yalnız SELECT)
        services.AddScoped<FinNex.Application.Interfaces.Kredit.IIsciKreditFaydaService, FinNex.Application.Services.Kredit.IsciKreditFaydaService>();
        services.AddScoped<FinNex.Application.Interfaces.Emeliyyat.IKocurmeService, FinNex.Application.Services.Emeliyyat.KocurmeService>();
        services.AddScoped<FinNex.Application.Interfaces.Emeliyyat.ITelebeKocurmeService, FinNex.Application.Services.Emeliyyat.TelebeKocurmeService>();
        // 20 000 USD aylıq limiti — əsaslandırma sənədlərinin açar siyahısı (07.09.2026)
        services.AddScoped<FinNex.Application.Interfaces.Emeliyyat.IKocurmeSenedNovuService, FinNex.Application.Services.Emeliyyat.KocurmeSenedNovuService>();
        // Avtopark — xidməti maşınlar, açar jurnalı, müddət izləmə
        services.AddScoped<FinNex.Application.Interfaces.Avtopark.IMasinService, FinNex.Application.Services.Avtopark.MasinService>();
        services.AddScoped<FinNex.Application.Interfaces.Avtopark.IMasinMuracietService, FinNex.Application.Services.Avtopark.MasinMuracietService>();
        services.AddScoped<FinNex.Application.Interfaces.Avtopark.IMasinMuddetService, FinNex.Application.Services.Avtopark.MasinMuddetService>();
        services.AddScoped<FinNex.Application.Interfaces.Risk.IRiskService, FinNex.Application.Services.Risk.RiskService>();
        services.AddScoped<FinNex.Application.Interfaces.Risk.IEmeliyyatRiskiHadisesiService, FinNex.Application.Services.Risk.EmeliyyatRiskiHadisesiService>();
        services.AddScoped<FinNex.Application.Interfaces.Risk.IEmeliyyatRiskiParametrleriService, FinNex.Application.Services.Risk.EmeliyyatRiskiParametrleriService>();
        services.AddScoped<FinNex.Application.Interfaces.Aml.IAmlHesabatService, FinNex.Application.Services.Aml.AmlHesabatService>();
        services.AddScoped<FinNex.Application.Interfaces.Aml.IMelumatBazasiService, FinNex.Application.Services.Aml.MelumatBazasiService>();
        services.AddScoped<FinNex.Application.Interfaces.Goaml.IGoamlService, FinNex.Application.Services.Goaml.GoamlService>();
        services.AddScoped<FinNex.Application.Interfaces.Muhasibat.IMuhasibatService, FinNex.Application.Services.Muhasibat.MuhasibatService>();
        services.AddScoped<FinNex.Application.Interfaces.Muhasibat.IHesabatSecilmisService, FinNex.Application.Services.Muhasibat.HesabatSecilmisService>();
        services.AddScoped<IVezifeService, VezifeService>();
        services.AddScoped<IMaasService, MaasService>();
        services.AddScoped<IIsciAyliqQazancService, IsciAyliqQazancService>();
        services.AddScoped<IXestelikService, XestelikService>();
        services.AddScoped<IYemekVeYolXerciService, YemekVeYolXerciService>();
        services.AddScoped<IIsciHYSDondurmaService, IsciHYSDondurmaService>();
        services.AddScoped<IDavamiyyetService, DavamiyyetService>();
        services.AddScoped<IAyliqElaveService, AyliqElaveService>();
        services.AddScoped<IIsciSiralamaService, IsciSiralamaService>();
        services.AddScoped<IKompensasiyaService, KompensasiyaService>();
        services.AddScoped<IDigerTutulmaService, DigerTutulmaService>();
        // Məzuniyyət Modulu Servisləri
        services.AddScoped<IMezuniyyetService, MezuniyyetService>();
        services.AddScoped<IMezuniyyetHuquqService, MezuniyyetHuquqService>();
        services.AddScoped<IMezuniyyetHuquqParametrleriService, MezuniyyetHuquqParametrleriService>();
        services.AddScoped<IVezifeIsStatusuService, VezifeIsStatusuService>();
        services.AddScoped<IIcazeService, IcazeService>();
        services.AddScoped<IEmrService, EmrService>();
        services.AddScoped<IMuhasibatHesabService, MuhasibatHesabService>();
        services.AddScoped<IMezuniyyetAvansService, MezuniyyetAvansService>();

        services.AddScoped<IDashboardService, DashboardService>();

        services.AddScoped<IIsciTeyinatService, IsciTeyinatService>();
        services.AddScoped<IIsciStrukturRoluService, IsciStrukturRoluService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IUserPermissionService, UserPermissionService>();

        services.AddScoped<IIsciMaliyeService, IsciMaliyeService>();
        services.AddScoped<IMaasNovuService, MaasNovuService>();
        services.AddScoped<IMaasParametriService, MaasParametriService>();
        services.AddScoped<IMaasDetayService, MaasDetayService>();
        services.AddScoped<IIsciMaasTarixcesiService, IsciMaasTarixcesiService>();

        services.AddScoped<IBildirisService, BildirisService>();
        services.AddScoped<IBildirisRouter, BildirisRouter>();
        services.AddScoped<IMesajService, MesajService>();
        services.AddScoped<IEvezediciTesdiqService, EvezediciTesdiqService>();

        services.AddScoped<ITapshiriqService, TapshiriqService>();
        services.AddScoped<IGorushService, GorushService>();
        services.AddScoped<IXatirlatmaService, XatirlatmaService>();

        // AddApplicationServices.cs — yeni servis əlavələri
        // Mövcud qeydiyyatlara əlavə edin:

        // ── Maaş Hesablama Engine ───────────────────────────────
        services.AddScoped<IMaasHesablamaService, MaasHesablamaService>();

        // ── Hesabat İzləmə ────────────────────────────
        services.AddScoped<IHesabatIzlemeService, HesabatIzlemeService>();


        // ── Parametri servisini yenilə (artıq var, sadəcə yoxla) ──
        // services.AddScoped<IMaasParametriService, MaasParametriService>();


        // Əgər BayramGunu və Balans üçün xüsuslü məntiq yazmamidinsa,
        // onları generik servis üzrindən belə qeydiyyatdan keçirə bilərsən:
        services.AddScoped(typeof(IServiceAsync<BayramGunu, BayramGunuDto, BayramGunuCreateDto, BayramGunuUpdateDto>), typeof(ServiceAsync<BayramGunu, BayramGunuDto, BayramGunuCreateDto, BayramGunuUpdateDto>));
        services.AddScoped(typeof(IServiceAsync<MezuniyyetBalans, MezuniyyetBalansDto, MezuniyyetBalansCreateDto, MezuniyyetBalansUpdateDto>), typeof(ServiceAsync<MezuniyyetBalans, MezuniyyetBalansDto, MezuniyyetBalansCreateDto, MezuniyyetBalansUpdateDto>));

        // ── Kassa Modul Servisləri (BMI frmExchange köçürülməsi) ──
        services.AddScoped<IKassaKursService, KassaKursService>();
        services.AddScoped<IKassaTesdiqEdiciService, KassaTesdiqEdiciService>();
        services.AddScoped<IKassaBildirisAlaniService, KassaBildirisAlaniService>();

        // ── DSMF Vahid Hesabat Forması (29.10.2026, pilot: Əlavə №1 Hissə 3) ──
        services.AddScoped<IDsmfHesabatService, DsmfHesabatService>();

        // ── Kredit Modul Servisləri ─────────────────────────
        services.AddScoped<IKreditBaxanIsciService, KreditBaxanIsciService>();
        services.AddScoped<IKomiteUzvuService, KomiteUzvuService>();
        services.AddScoped<IKreditMuracietService, KreditMuracietService>();

        // ── BMI Partner (bmibaku.az) giriş (intake) cədvəli — 14.12.2026 ────
        services.AddScoped<IBmiPartnerMuracietService, BmiPartnerMuracietService>();

        services.AddScoped<IKreditQerarService, KreditQerarService>();
        services.AddScoped<IKreditReddSebebiService, KreditReddSebebiService>();
        services.AddScoped<IKreditArayisService, KreditArayisService>();
        services.AddScoped<IKreditZaminService, KreditZaminService>();
        services.AddScoped<IKreditRandevuService, KreditRandevuService>();
        services.AddScoped<IKreditSmsService, KreditSmsService>();
        services.AddScoped<IKreditMuqavileService, KreditMuqavileService>();
        services.AddScoped<IKreditMuqavileNomreService, KreditMuqavileNomreService>();
        services.AddScoped<IMuqavileSayghacService, MuqavileSayghacService>();
        services.AddScoped<IMuqavileSayghacImportService, MuqavileSayghacImportService>();

        // ── PİD (Problemli İşlər Departamenti) ─────────────────
        services.AddScoped<FinNex.Application.Interfaces.Pid.IPidSmsSablonService,
                           FinNex.Application.Services.Pid.PidSmsSablonService>();
        services.AddScoped<FinNex.Application.Interfaces.Pid.IPidSmsService,
                           FinNex.Application.Services.Pid.PidSmsService>();
        services.AddScoped<FinNex.Application.Interfaces.Pid.IMehkemeIsiService,
                           FinNex.Application.Services.Pid.MehkemeIsiService>();
        services.AddScoped<FinNex.Application.Interfaces.Pid.IOdenisNezaretiService,
                           FinNex.Application.Services.Pid.OdenisNezaretiService>();
        services.AddScoped<FinNex.Application.Interfaces.Pid.IMehkemeCedvelService,
                           FinNex.Application.Services.Pid.MehkemeCedvelService>();

        // ── Jeton (Gamification) Modulu ────────────────────
        services.AddScoped<IJetonService, JetonService>();
        services.AddScoped<IReytingService, ReytingService>();
        services.AddScoped<IJetonTeklifleriService, JetonTeklifleriService>();

        // ── Gələn Mail Modulu (IMAP — xərici) ─────────────────
        services.AddScoped<IGelenMailService, GelenMailService>();
        services.AddScoped<IAnthropicService, AnthropicService>();
        services.AddScoped<IAttachmentTextExtractor, AttachmentTextExtractor>();

        // ── Göndərilən Mail Modulu (IMAP Sent — 12.10.2026) ────
        services.AddScoped<IGedenMailService, GedenMailService>();
        services.AddScoped<IMailIzlemeService, MailIzlemeService>();

        // ── AI Sənəd Modulları ─────────────────────────────
        services.AddScoped<ISenedAiService, SenedAiService>();

        // ── AI İstifadə Jurnalı (07.12.2026) — Admin siyahısının mənbəyi ──
        services.AddScoped<FinNex.Application.Interfaces.AI.IAiIstifadeJurnaliService, FinNex.Application.Services.AI.AiIstifadeJurnaliService>();

        // ── HR Məsləhətçi AI Modulu ────────────────────────
        services.AddScoped<IHRMeslehetciService, HRMeslehetciService>();

        // ── Daxili Maarifləndirmə (27.10.2026, pilot) ──────
        services.AddScoped<FinNex.Application.Interfaces.AI.IMarifAiService, FinNex.Application.Services.AI.MarifAiService>();
        services.AddScoped<FinNex.Application.Interfaces.Marif.IMarifService, FinNex.Application.Services.Marif.MarifService>();
        services.AddScoped<FinNex.Application.Interfaces.Paylasim.IPaylasimService, FinNex.Application.Services.Paylasim.PaylasimService>();

        // Sikayet Modulu ──────
        services.AddScoped<ISikayetService, SikayetService>();
    }
}
