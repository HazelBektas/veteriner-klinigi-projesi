using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public enum RandevuDurumu
    {
        Bekliyor,
        Onaylandi,
        Reddedildi,
        Tamamlandi
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        [Required]
        public int HizmetId { get; set; }
        public Hizmet Hizmet { get; set; } = null!;

        [Required]
        public int VeterinerId { get; set; }
        public Veteriner Veteriner { get; set; } = null!;

        [Required]
        public DateTime BaslangicTarihSaat { get; set; }

        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        public string? MuayeneNotu { get; set; }
    }
}