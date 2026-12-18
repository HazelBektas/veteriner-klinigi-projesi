using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Sistem rolleri
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // Varsayılan yönetici hesabı
            var adminEmail = "b241210006@sakarya.edu.tr";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Klinik Yöneticisi",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, "sau");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Örnek veteriner hesabı
            var vetEmail = "vet@klinik.com";
            var vetUser = await userManager.FindByEmailAsync(vetEmail);
            if (vetUser == null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = vetEmail,
                    Email = vetEmail,
                    FullName = "Dr. Ahmet Yılmaz",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(vetUser, "vet123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
                }
            }

            // Örnek hizmetler
            if (!await context.Hizmetler.AnyAsync())
            {
                var hizmetler = new List<Hizmet>
                {
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol", SureDakika = 30, Ucret = 500 },
                    new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz veya iç-dış parazit", SureDakika = 20, Ucret = 400 },
                    new Hizmet { Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği", SureDakika = 60, Ucret = 1500 },
                    new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi ve tırnak bakımı", SureDakika = 45, Ucret = 650 }
                };
                context.Hizmetler.AddRange(hizmetler);
                await context.SaveChangesAsync();
            }

            // Örnek veteriner ve haftalık çalışma programı
            if (!await context.Veterinerler.AnyAsync())
            {
                var tumHizmetler = await context.Hizmetler.ToListAsync();
                var vet1 = new Veteriner
                {
                    AdSoyad = "Dr. Ahmet Yılmaz",
                    UzmanlikAlani = "Küçük Hayvan & Dahiliye",
                    UserId = vetUser?.Id
                };
                context.Veterinerler.Add(vet1);
                await context.SaveChangesAsync();

                foreach (var hizmet in tumHizmetler)
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = vet1.Id,
                        HizmetId = hizmet.Id
                    });
                }

                // Pazartesi - Cuma 09:00 - 17:00
                for (int d = (int)DayOfWeek.Monday; d <= (int)DayOfWeek.Friday; d++)
                {
                    context.VeterinerProgramlari.Add(new VeterinerProgrami
                    {
                        VeterinerId = vet1.Id,
                        Gun = (DayOfWeek)d,
                        BaslangicSaati = new TimeSpan(9, 0, 0),
                        BitisSaati = new TimeSpan(17, 0, 0)
                    });
                }

                await context.SaveChangesAsync();
            }
        }
    }
}