using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Aciklama { get; set; }

        [Required]
        [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
        public int SureDakika { get; set; }

        [Required]
        [Range(0, 100000, ErrorMessage = "Ücret geçerli bir değer olmalıdır.")]
        public decimal Ucret { get; set; }

        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}