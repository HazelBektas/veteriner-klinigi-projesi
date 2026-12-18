using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veterinarian
    {
        public int Id { get; set; }

        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        [Required(ErrorMessage = "Hekim adı zorunludur.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string Specialty { get; set; } = string.Empty;

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
        public ICollection<VeterinarianSchedule> Schedules { get; set; } = new List<VeterinarianSchedule>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}