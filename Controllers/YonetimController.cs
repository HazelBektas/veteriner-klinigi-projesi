using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin,Veteriner")]
    public class YonetimController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public YonetimController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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
        [Authorize(Roles = "Admin")]
[HttpGet]
public async Task<IActionResult> VeterinerEkle()
{
    ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    return View();
}

[Authorize(Roles = "Admin")]
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> VeterinerEkle(
    string adSoyad,
    string uzmanlikAlani,
    string email,
    string sifre,
    int[]? seciliHizmetler)
{
    if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
    {
        ModelState.AddModelError("", "Ad Soyad, E-posta ve Şifre alanları zorunludur.");
        ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View();
    }

    var mevcutKullanici = await _userManager.FindByEmailAsync(email);
    if (mevcutKullanici != null)
    {
        ModelState.AddModelError("", "Bu e-posta adresi zaten kayıtlı.");
        ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View();
    }

    var kullanici = new ApplicationUser
    {
        UserName = email,
        Email = email,
        FullName = adSoyad,
        EmailConfirmed = true
    };

    var sonuc = await _userManager.CreateAsync(kullanici, sifre);
    if (!sonuc.Succeeded)
    {
        foreach (var err in sonuc.Errors)
            ModelState.AddModelError("", err.Description);

        ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View();
    }

    await _userManager.AddToRoleAsync(kullanici, "Veteriner");

    var veteriner = new Veteriner
    {
        AdSoyad = adSoyad,
        UzmanlikAlani = uzmanlikAlani ?? "Genel",
        UserId = kullanici.Id
    };

    _context.Veterinerler.Add(veteriner);
    await _context.SaveChangesAsync();

    // Seçilen hizmetleri bağla
    if (seciliHizmetler != null)
    {
        foreach (var hizmetId in seciliHizmetler)
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veteriner.Id,
                HizmetId = hizmetId
            });
        }
    }

    // Varsayılan hafta içi 09:00 - 17:00 çalışma programı ekle
    DayOfWeek[] gunler = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
    foreach (var gun in gunler)
    {
        _context.VeterinerProgramlari.Add(new VeterinerProgrami
        {
            VeterinerId = veteriner.Id,
            Gun = gun,
            BaslangicSaati = new TimeSpan(9, 0, 0),
            BitisSaati = new TimeSpan(17, 0, 0)
        });
    }

    await _context.SaveChangesAsync();
    TempData["Basari"] = $"{adSoyad} veteriner hekim olarak eklendi.";
    return RedirectToAction(nameof(Veterinerler));
}
    }
}