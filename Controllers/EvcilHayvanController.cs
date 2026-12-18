using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EvcilHayvanController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Giriş yapan kullanıcının evcil hayvanlarını listeler
        public async Task<IActionResult> Listele()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .Where(e => e.SahipId == kullaniciId)
                .ToListAsync();

            return View(hayvanlar);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan model)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId))
                return Challenge();

            model.SahipId = kullaniciId;
            ModelState.Remove(nameof(model.SahipId));
            ModelState.Remove(nameof(model.Sahip));

            if (!ModelState.IsValid)
                return View(model);

            _context.EvcilHayvanlar.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Listele));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan model)
        {
            if (id != model.Id)
                return BadRequest();

            var kullaniciId = _userManager.GetUserId(User);
            var mevcut = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);

            if (mevcut == null)
                return NotFound();

            ModelState.Remove(nameof(model.SahipId));
            ModelState.Remove(nameof(model.Sahip));

            if (!ModelState.IsValid)
                return View(model);

            mevcut.Ad = model.Ad;
            mevcut.Tur = model.Tur;
            mevcut.Irk = model.Irk;
            mevcut.DogumTarihi = model.DogumTarihi;
            mevcut.KiloKg = model.KiloKg;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Listele));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);

            if (hayvan != null)
            {
                _context.EvcilHayvanlar.Remove(hayvan);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Listele));
        }

        // Evcil hayvana ait aşı geçmişi ve yeni aşı ekleme ekranı
        [HttpGet]
        public async Task<IActionResult> Asilar(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(int evcilHayvanId, string asiAdi, DateTime yapildigiTarih, DateTime? sonrakiDozTarihi)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            if (!string.IsNullOrWhiteSpace(asiAdi))
            {
                var kayit = new AsiKaydi
                {
                    EvcilHayvanId = evcilHayvanId,
                    AsiAdi = asiAdi.Trim(),
                    YapildigiTarih = yapildigiTarih,
                    SonrakiDozTarihi = sonrakiDozTarihi
                };
                _context.AsiKayitlari.Add(kayit);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Asilar), new { id = evcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.SahipId == kullaniciId);

            if (kayit == null)
                return NotFound();

            var hayvanId = kayit.EvcilHayvanId;
            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Asilar), new { id = hayvanId });
        }
    }
}