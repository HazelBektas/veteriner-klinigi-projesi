using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    public record RandevuOlusturIstek(
        int EvcilHayvanId,
        int HizmetId,
        int VeterinerId,
        DateTime BaslangicTarihSaat
    );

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

        // Tüm klinik hizmetlerini listeler
        [HttpGet("hizmetler")]
        public async Task<IActionResult> HizmetleriGetir()
        {
            var hizmetler = await _context.Hizmetler
                .Select(h => new
                {
                    h.Id,
                    h.Ad,
                    h.Aciklama,
                    h.SureDakika,
                    h.Ucret
                })
                .ToListAsync();

            return Ok(hizmetler);
        }

        // Seçilen hizmet ve tarih için uygun veteriner ve saat aralıklarını döner
        [HttpGet("uygun-saatler")]
        public async Task<IActionResult> UygunSaatleriGetir([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
        {
            var saatler = await _clinicService.UygunSaatleriGetirAsync(hizmetId, tarih);
            var sonuc = saatler.Select(s => new
            {
                s.VeterinerId,
                s.VeterinerAdi,
                s.UzmanlikAlani,
                Baslangic = s.BaslangicSaati.ToString(@"hh\:mm"),
                Bitis = s.BitisSaati.ToString(@"hh\:mm")
            });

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

        // Ortak servis katmanını kullanarak yeni randevu talebi oluşturur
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

            return Ok(new
            {
                basarili = true,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id
            });
        }
    }
}