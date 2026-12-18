using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    }
}