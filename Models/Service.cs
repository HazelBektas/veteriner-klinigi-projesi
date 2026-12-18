using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        [Required]
        [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
        public int DurationMinutes { get; set; }

        [Required]
        [Range(0, 100000, ErrorMessage = "Ücret geçerli bir değer olmalıdır.")]
        public decimal Price { get; set; }

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}