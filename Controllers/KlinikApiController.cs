using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);
    public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlani, List<string> Hizmetler);
    public record UygunSaatDto(int VeterinerId, string VeterinerAdi, string UzmanlikAlani, string Baslangic, string Bitis);
    public record RandevuOlusturIstek(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime BaslangicTarihSaat);

    [ApiController]
    [Route("api/klinik")]
    public class KlinikApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IClinicService _clinicService;
        private readonly UserManager<ApplicationUser> _userManager;

        public KlinikApiController(
            ApplicationDbContext context,
            IClinicService clinicService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _clinicService = clinicService;
            _userManager = userManager;
        }

        // Tüm klinik hizmetlerini DTO olarak listeler
        [HttpGet("hizmetler")]
        public async Task<ActionResult<IEnumerable<HizmetDto>>> HizmetleriGetir()
        {
            var hizmetler = await _context.Hizmetler
                .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
                .ToListAsync();

            return Ok(hizmetler);
        }

        // Tüm veteriner hekimleri verdikleri hizmetlerle birlikte DTO olarak listeler
        [HttpGet("veterinerler")]
        public async Task<ActionResult<IEnumerable<VeterinerDto>>> VeterinerleriGetir()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Select(v => new VeterinerDto(
                    v.Id,
                    v.AdSoyad,
                    v.UzmanlikAlani,
                    v.VeterinerHizmetler.Select(vh => vh.Hizmet.Ad).ToList()))
                .ToListAsync();

            return Ok(veterinerler);
        }

        // Seçilen hizmet ve tarih için uygun veteriner ve saat aralıklarını DTO olarak döner
        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<IEnumerable<UygunSaatDto>>> UygunSaatleriGetir(
            [FromQuery] int hizmetId,
            [FromQuery] DateTime tarih)
        {
            if (hizmetId <= 0)
                return BadRequest(new { hata = "Geçerli bir hizmetId girilmelidir." });

            var saatler = await _clinicService.UygunSaatleriGetirAsync(hizmetId, tarih);
            var sonuc = saatler.Select(s => new UygunSaatDto(
                s.VeterinerId,
                s.VeterinerAdi,
                s.UzmanlikAlani,
                s.BaslangicSaati.ToString(@"hh\:mm"),
                s.BitisSaati.ToString(@"hh\:mm")
            )).ToList();

            return Ok(sonuc);
        }

        // Giriş yapmış kullanıcının evcil hayvanlarına ait aşı takvimini döner
        [Authorize]
        [HttpGet("asi-takvimi")]
        public async Task<IActionResult> AsiTakviminiGetir([FromQuery] string? hayvanAdi = null)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId))
                return Unauthorized();

            var kayitlar = await _clinicService.AsiTakviminiGetirAsync(kullaniciId, hayvanAdi);
            return Ok(kayitlar);
        }

        // Ortak servis katmanını kullanarak yeni randevu talebi oluşturur (201 Created)
        [Authorize]
        [HttpPost("randevu-olustur")]
        public async Task<IActionResult> RandevuOlustur([FromBody] RandevuOlusturIstek istek)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId))
                return Unauthorized();

            var sonuc = await _clinicService.RandevuOlusturAsync(
                kullaniciId,
                istek.EvcilHayvanId,
                istek.HizmetId,
                istek.VeterinerId,
                istek.BaslangicTarihSaat
            );

            if (!sonuc.Basarili)
                return BadRequest(new { basarili = false, mesaj = sonuc.Mesaj });

            return StatusCode(StatusCodes.Status201Created, new
            {
                basarili = true,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id
            });
        }
    }
}