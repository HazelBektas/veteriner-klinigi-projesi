using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Pet
    {
        public int Id { get; set; }

        [Required]
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser Owner { get; set; } = null!;

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur (Kedi, Köpek vb.).")]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Breed { get; set; }

        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Range(0.1, 200, ErrorMessage = "Kilo geçerli bir değer olmalıdır.")]
        public double WeightKg { get; set; }

        public string? PhotoUrl { get; set; }

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}