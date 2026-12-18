using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        [Required(ErrorMessage = "Hekim adı zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
        public ICollection<VeterinerProgrami> Programlar { get; set; } = new List<VeterinerProgrami>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}