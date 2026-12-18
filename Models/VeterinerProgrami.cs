using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    // Hekimin haftalık çalışma gün ve saatleri
    public class VeterinerProgrami
    {
        public int Id { get; set; }

        [Required]
        public int VeterinerId { get; set; }
        public Veteriner Veteriner { get; set; } = null!;

        [Required]
        public DayOfWeek Gun { get; set; }

        [Required]
        public TimeSpan BaslangicSaati { get; set; }

        [Required]
        public TimeSpan BitisSaati { get; set; }
    }
}