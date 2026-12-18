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

            // 1. Roller
            string[] roles = { "Admin", "Veteriner", "Uye" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // varsayılan yönetici hesabı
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

            // Örnek Veteriner Kullanıcısı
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

            // Örnek Hizmetler
            if (!await context.Services.AnyAsync())
            {
                var services = new List<Service>
                {
                    new Service { Name = "Genel Muayene", Description = "Detaylı fiziksel kontrol", DurationMinutes = 30, Price = 500 },
                    new Service { Name = "Aşı Uygulaması", Description = "Karma, kuduz veya iç-dış parazit", DurationMinutes = 20, Price = 400 },
                    new Service { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 60, Price = 1500 },
                    new Service { Name = "Tıraş ve Bakım", Description = "Tüy kesimi ve tırnak bakımı", DurationMinutes = 45, Price = 650 }
                };
                context.Services.AddRange(services);
                await context.SaveChangesAsync();
            }

            // Örnek Veteriner ve Müsaitlik Saatleri
            if (!await context.Veterinarians.AnyAsync())
            {
                var allServices = await context.Services.ToListAsync();
                var vet1 = new Veterinarian
                {
                    FullName = "Dr. Ahmet Yılmaz",
                    Specialty = "Küçük Hayvan & Dahiliye",
                    UserId = vetUser?.Id
                };
                context.Veterinarians.Add(vet1);
                await context.SaveChangesAsync();

                foreach (var s in allServices)
                {
                    context.VeterinarianServices.Add(new VeterinarianService
                    {
                        VeterinarianId = vet1.Id,
                        ServiceId = s.Id
                    });
                }

                // Pazartesi - Cuma 09:00 - 17:00
                for (int d = (int)DayOfWeek.Monday; d <= (int)DayOfWeek.Friday; d++)
                {
                    context.VeterinarianSchedules.Add(new VeterinarianSchedule
                    {
                        VeterinarianId = vet1.Id,
                        DayOfWeek = (DayOfWeek)d,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(17, 0, 0)
                    });
                }

                await context.SaveChangesAsync();
            }
        }
    }
}