using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime YapildigiTarih { get; set; }

        [DataType(DataType.Date)]
        public DateTime? SonrakiDozTarihi { get; set; }
    }
}