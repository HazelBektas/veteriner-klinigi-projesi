using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin,Veteriner")]
    public class YonetimController : Controller
    {
        private readonly ApplicationDbContext _context;

        public YonetimController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Tüm randevuları listeler (Admin ve Veteriner)
        public async Task<IActionResult> Randevular()
        {
            var randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .OrderByDescending(r => r.BaslangicTarihSaat)
                .ToListAsync();

            return View(randevular);
        }

        // Randevu durumunu günceller ve isteğe bağlı muayene notu kaydeder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuGuncelle(int id, RandevuDurumu durum, string? muayeneNotu)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null)
                return NotFound();

            randevu.Durum = durum;
            if (muayeneNotu != null)
            {
                randevu.MuayeneNotu = muayeneNotu.Trim();
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu durumu güncellendi.";
            return RedirectToAction(nameof(Randevular));
        }

        // Klinik hizmetlerini listeler (Sadece Admin)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Hizmetler()
        {
            var hizmetler = await _context.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();

            return View(hizmetler);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult HizmetEkle()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Hizmetler.Add(model);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Yeni hizmet eklendi.";
            return RedirectToAction(nameof(Hizmetler));
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> HizmetDuzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
                return NotFound();

            return View(hizmet);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetDuzenle(int id, Hizmet model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var mevcut = await _context.Hizmetler.FindAsync(id);
            if (mevcut == null)
                return NotFound();

            mevcut.Ad = model.Ad;
            mevcut.Aciklama = model.Aciklama;
            mevcut.SureDakika = model.SureDakika;
            mevcut.Ucret = model.Ucret;

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Hizmet bilgileri güncellendi.";
            return RedirectToAction(nameof(Hizmetler));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Hizmet silindi.";
            }

            return RedirectToAction(nameof(Hizmetler));
        }

        // Veterinerleri ve haftalık çalışma programlarını listeler (Sadece Admin)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Veterinerler()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Programlar)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .ToListAsync();

            return View(veterinerler);
        }
    }
}