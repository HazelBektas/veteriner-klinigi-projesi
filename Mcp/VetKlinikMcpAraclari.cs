using System.Text.Json;
using VetKlinik.Services;

namespace VetKlinik.Mcp
{
    /// <summary>
    /// Klinik iş mantığını (ClinicService) dış sistemlerin ve yapay zeka asistanlarının
    /// kullanabilmesi için standart MCP araç (tool) formatında sunan katman.
    /// </summary>
    public class VetKlinikMcpAraclari
    {
        private readonly IClinicService _clinicService;

        public VetKlinikMcpAraclari(IClinicService clinicService)
        {
            _clinicService = clinicService;
        }

        // Desteklenen MCP araçlarının şema tanımları (tools/list için)
        public static object AracTanimlariniGetir() => new object[]
        {
            new
            {
                name = "uygun_saatler",
                description = "Seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saatlerini listeler.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        hizmetId = new { type = "integer", description = "Hizmetin veritabanı Id değeri" },
                        tarih = new { type = "string", description = "Tarih (YYYY-MM-DD formatında)" }
                    },
                    required = new[] { "hizmetId", "tarih" }
                }
            },
            new
            {
                name = "asi_takvimi",
                description = "Belirtilen kullanıcının evcil hayvanlarına ait geçmiş ve yaklaşan aşı kayıtlarını getirir.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        sahipId = new { type = "string", description = "Evcil hayvan sahibinin kullanıcı Id değeri" },
                        hayvanAdi = new { type = "string", description = "İsteğe bağlı evcil hayvan adı filtresi" }
                    },
                    required = new[] { "sahipId" }
                }
            },
            new
            {
                name = "randevu_olustur",
                description = "Çakışma ve çalışma saati kontrolü yaparak yeni bir randevu talebi oluşturur.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        sahipId = new { type = "string", description = "Evcil hayvan sahibinin kullanıcı Id değeri" },
                        evcilHayvanId = new { type = "integer", description = "Evcil hayvan Id değeri" },
                        hizmetId = new { type = "integer", description = "Hizmet Id değeri" },
                        veterinerId = new { type = "integer", description = "Veteriner hekim Id değeri" },
                        baslangicTarihSaat = new { type = "string", description = "ISO formatında tarih ve saat (Örn: 2026-12-21T10:00:00)" }
                    },
                    required = new[] { "sahipId", "evcilHayvanId", "hizmetId", "veterinerId", "baslangicTarihSaat" }
                }
            }
        };

        // Gelen araç çağrısını ilgili ClinicService metoduna yönlendirir
        public async Task<object> AracCalistirAsync(string aracAdi, JsonElement argumanlar)
        {
            switch (aracAdi)
            {
                case "uygun_saatler":
                {
                    var hizmetId = argumanlar.GetProperty("hizmetId").GetInt32();
                    var tarihStr = argumanlar.GetProperty("tarih").GetString();
                    if (!DateTime.TryParse(tarihStr, out var tarih))
                        return new { hata = "Geçersiz tarih formatı. Örnek: 2026-12-21" };

                    var saatler = await _clinicService.UygunSaatleriGetirAsync(hizmetId, tarih);
                    return saatler.Select(s => new
                    {
                        s.VeterinerId,
                        s.VeterinerAdi,
                        s.UzmanlikAlani,
                        Baslangic = s.BaslangicSaati.ToString(@"hh\:mm"),
                        Bitis = s.BitisSaati.ToString(@"hh\:mm")
                    });
                }

                case "asi_takvimi":
                {
                    var sahipId = argumanlar.GetProperty("sahipId").GetString() ?? string.Empty;
                    string? hayvanAdi = argumanlar.TryGetProperty("hayvanAdi", out var adProp)
                        ? adProp.GetString()
                        : null;

                    return await _clinicService.AsiTakviminiGetirAsync(sahipId, hayvanAdi);
                }

                case "randevu_olustur":
                {
                    var sahipId = argumanlar.GetProperty("sahipId").GetString() ?? string.Empty;
                    var evcilHayvanId = argumanlar.GetProperty("evcilHayvanId").GetInt32();
                    var hizmetId = argumanlar.GetProperty("hizmetId").GetInt32();
                    var veterinerId = argumanlar.GetProperty("veterinerId").GetInt32();
                    var baslangicStr = argumanlar.GetProperty("baslangicTarihSaat").GetString();

                    if (!DateTime.TryParse(baslangicStr, out var baslangicTarihSaat))
                        return new { basarili = false, mesaj = "Geçersiz tarih/saat formatı." };

                    var sonuc = await _clinicService.RandevuOlusturAsync(
                        sahipId, evcilHayvanId, hizmetId, veterinerId, baslangicTarihSaat);

                    return new
                    {
                        basarili = sonuc.Basarili,
                        mesaj = sonuc.Mesaj,
                        randevuId = sonuc.Randevu?.Id
                    };
                }

                default:
                    return new { hata = $"Bilinmeyen MCP aracı: {aracAdi}" };
            }
        }
    }
}