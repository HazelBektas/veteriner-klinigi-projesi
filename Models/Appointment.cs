using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public enum AppointmentStatus
    {
        Bekliyor,
        Onaylandi,
        Reddedildi,
        Tamamlandi
    }

    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public int PetId { get; set; }
        public Pet Pet { get; set; } = null!;

        [Required]
        public int ServiceId { get; set; }
        public Service Service { get; set; } = null!;

        [Required]
        public int VeterinarianId { get; set; }
        public Veterinarian Veterinarian { get; set; } = null!;

        [Required]
        public DateTime StartDateTime { get; set; }

        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

        [StringLength(1000)]
        public string? ExaminationNote { get; set; }
    }
}