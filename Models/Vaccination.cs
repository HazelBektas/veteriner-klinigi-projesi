using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Vaccination
    {
        public int Id { get; set; }

        [Required]
        public int PetId { get; set; }
        public Pet Pet { get; set; } = null!;

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string VaccineName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateAdministered { get; set; }

        [DataType(DataType.Date)]
        public DateTime? NextDoseDate { get; set; }
    }
}