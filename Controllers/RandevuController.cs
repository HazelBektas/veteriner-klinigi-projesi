using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IClinicService _clinicService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IClinicService clinicService)
        {
            _context = context;
            _userManager = userManager;
            _clinicService = clinicService;
        }

        // Giriş yapan kullanıcının tüm randevularını listeler
        public async Task<IActionResult> Listele()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvan.SahipId == kullaniciId)
                .OrderByDescending(r => r.BaslangicTarihSaat)
                .ToListAsync();

            return View(randevular);
        }

        [HttpGet]
        public async Task<IActionResult> Al()
        {
            var kullaniciId = _userManager.GetUserId(User);
            ViewBag.EvcilHayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == kullaniciId)
                .ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();

            return View();
        }

        // Seçilen hizmet ve tarih için uygun saatleri JSON olarak döner
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
        {
            var saatler = await _clinicService.UygunSaatleriGetirAsync(hizmetId, tarih, dolulariDahilEt: true);
            var sonuc = saatler.Select(s => new
            {
                veterinerId = s.VeterinerId,
                veterinerAdi = s.VeterinerAdi,
                uzmanlikAlani = s.UzmanlikAlani,
                baslangic = s.BaslangicSaati.ToString(@"hh\:mm"),
                bitis = s.BitisSaati.ToString(@"hh\:mm"),
                doluMu = s.DoluMu
            });

            return Json(sonuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(int evcilHayvanId, int hizmetId, int veterinerId, DateTime tarih, string saat)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId))
                return Challenge();

            if (!TimeSpan.TryParse(saat, out var baslangicSaati))
            {
                TempData["Hata"] = "Lütfen geçerli bir randevu saati seçiniz.";
                return RedirectToAction(nameof(Al));
            }

            var baslangicTarihSaat = tarih.Date.Add(baslangicSaati);
            var sonuc = await _clinicService.RandevuOlusturAsync(
                kullaniciId, evcilHayvanId, hizmetId, veterinerId, baslangicTarihSaat);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Al));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Listele));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan.SahipId == kullaniciId);

            if (randevu != null && randevu.Durum == RandevuDurumu.Bekliyor)
            {
                _context.Randevular.Remove(randevu);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevu talebi iptal edildi.";
            }

            return RedirectToAction(nameof(Listele));
        }
    }
}