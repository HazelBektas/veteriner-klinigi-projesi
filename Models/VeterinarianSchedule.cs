using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class VeterinarianSchedule
    {
        public int Id { get; set; }

        [Required]
        public int VeterinarianId { get; set; }
        public Veterinarian Veterinarian { get; set; } = null!;

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }
    }
}