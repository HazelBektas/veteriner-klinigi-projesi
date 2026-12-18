using VetKlinik.Models;

namespace VetKlinik.Services
{
    public record UygunSaatDto(
        int VeterinerId,
        string VeterinerAdi,
        string UzmanlikAlani,
        TimeSpan BaslangicSaati,
        TimeSpan BitisSaati,
        bool DoluMu = false
    );

    public record AsiTakvimiDto(
        int Id,
        int EvcilHayvanId,
        string HayvanAdi,
        string AsiAdi,
        DateTime YapildigiTarih,
        DateTime? SonrakiDozTarihi,
        bool YaklasiyorMu
    );

    public record IslemSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null);

    public interface IClinicService
    {
        Task<List<AsiTakvimiDto>> AsiTakviminiGetirAsync(string sahipId, string? hayvanAdi = null);
        Task<IslemSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangicTarihSaat);
        Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, bool dolulariDahilEt = false);
    }
}