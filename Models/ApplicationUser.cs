using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Fundwise.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        public string CNIC { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        public string MobileNumber { get; set; } = string.Empty;

        [Required]
        public DateTime DateOfBirth { get; set; }

        [StringLength(30)]
        public string? AccountNumber { get; set; }
    }
}
