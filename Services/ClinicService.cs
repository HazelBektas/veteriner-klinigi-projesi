using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    public class ClinicService : IClinicService
    {
        private readonly ApplicationDbContext _context;

        public ClinicService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Seçilen hizmet ve tarih için uygun hekim ve boş saat aralıklarını hesaplar
        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, bool dolulariDahilEt = false)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return new List<UygunSaatDto>();

            var hedefGun = tarih.DayOfWeek;
            var hedefTarih = tarih.Date;

            var veterinerler = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Programlar)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                .ToListAsync();

            var mevcutRandevular = await _context.Randevular
                .Where(r => r.BaslangicTarihSaat.Date == hedefTarih && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var sonuc = new List<UygunSaatDto>();
            var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

            foreach (var vet in veterinerler)
            {
                var program = vet.Programlar.FirstOrDefault(p => p.Gun == hedefGun);
                if (program == null)
                    continue;

                var vetRandevulari = mevcutRandevular
                    .Where(r => r.VeterinerId == vet.Id)
                    .ToList();

                for (var suAn = program.BaslangicSaati; suAn + sure <= program.BitisSaati; suAn += TimeSpan.FromMinutes(30))
                {
                    var slotBaslangic = hedefTarih.Add(suAn);
                    var slotBitis = slotBaslangic.Add(sure);

                    bool cakismaVar = vetRandevulari.Any(r =>
                    {
                        var rBaslangic = r.BaslangicTarihSaat;
                        var rBitis = rBaslangic.AddMinutes(r.SureDakika);
                        return slotBaslangic < rBitis && slotBitis > rBaslangic;
                    });

                    if (!cakismaVar || dolulariDahilEt)
                    {
                        sonuc.Add(new UygunSaatDto(
                            vet.Id,
                            vet.AdSoyad,
                            vet.UzmanlikAlani,
                            suAn,
                            suAn + sure,
                            cakismaVar
                        ));
                    }
                }
            }

            return sonuc;
        }

        // Kullanıcının evcil hayvanlarına ait geçmiş ve yaklaşan aşıları döner
        public async Task<List<AsiTakvimiDto>> AsiTakviminiGetirAsync(string sahipId, string? hayvanAdi = null)
        {
            var sorgu = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan.SahipId == sahipId);

            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var arananAd = hayvanAdi.Trim().ToLower();
                sorgu = sorgu.Where(a => a.EvcilHayvan.Ad.ToLower().Contains(arananAd));
            }

            var bugun = DateTime.Today;

            return await sorgu
                .OrderByDescending(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .Select(a => new AsiTakvimiDto(
                    a.Id,
                    a.EvcilHayvanId,
                    a.EvcilHayvan.Ad,
                    a.AsiAdi,
                    a.YapildigiTarih,
                    a.SonrakiDozTarihi,
                    a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun
                ))
                .ToListAsync();
        }

        // Hizmet süresi ve hekim müsaitliğini kontrol ederek "Bekliyor" durumunda randevu oluşturur
        public async Task<IslemSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangicTarihSaat)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
            if (hayvan == null)
                return new IslemSonucu(false, "Seçilen evcil hayvan bulunamadı veya bu hesaba ait değil.");

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return new IslemSonucu(false, "Seçilen hizmet bulunamadı.");

            var vet = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Programlar)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (vet == null)
                return new IslemSonucu(false, "Seçilen veteriner hekim bulunamadı.");

            if (!vet.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                return new IslemSonucu(false, $"{vet.AdSoyad} bu hizmeti ({hizmet.Ad}) vermemektedir.");

            if (baslangicTarihSaat < DateTime.Now)
                return new IslemSonucu(false, "Geçmiş bir tarihe randevu oluşturulamaz.");

            var program = vet.Programlar.FirstOrDefault(p => p.Gun == baslangicTarihSaat.DayOfWeek);
            var istenenBaslangic = baslangicTarihSaat.TimeOfDay;
            var istenenBitis = istenenBaslangic.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            if (program == null || istenenBaslangic < program.BaslangicSaati || istenenBitis > program.BitisSaati)
                return new IslemSonucu(false, $"{vet.AdSoyad} seçilen gün veya saatte müsait değildir.");

            var bitisTarihSaat = baslangicTarihSaat.AddMinutes(hizmet.SureDakika);

            var mevcutRandevular = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.BaslangicTarihSaat.Date == baslangicTarihSaat.Date
                         && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var cakisan = mevcutRandevular.FirstOrDefault(r =>
            {
                var rBaslangic = r.BaslangicTarihSaat;
                var rBitis = rBaslangic.AddMinutes(r.SureDakika);
                return baslangicTarihSaat < rBitis && bitisTarihSaat > rBaslangic;
            });

            if (cakisan != null)
            {
                var cakisanBitis = cakisan.BaslangicTarihSaat.AddMinutes(cakisan.SureDakika);
                return new IslemSonucu(false, $"Seçilen saat aralığı {cakisan.BaslangicTarihSaat:HH:mm} - {cakisanBitis:HH:mm} arasındaki başka bir randevu ile çakışıyor.");
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                BaslangicTarihSaat = baslangicTarihSaat,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return new IslemSonucu(true, "Randevu talebiniz oluşturuldu ve onay bekliyor.", randevu);
        }
    }
}