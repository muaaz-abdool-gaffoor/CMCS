using System.ComponentModel.DataAnnotations;

namespace CMCSPrototype.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Role { get; set; } = string.Empty; // "Lecturer", "Coordinator", "Manager", "HR"

        [Range(0, 10000)]
        public decimal? HourlyRate { get; set; } // Only for Lecturers

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? LastLoginDate { get; set; }

        // Navigation property
        public virtual ICollection<Claim> Claims { get; set; } = new List<Claim>();
    }

    public static class UserRoles
    {
        public const string HR = "HR";
        public const string Lecturer = "Lecturer";
        public const string Coordinator = "Coordinator";
        public const string Manager = "Manager";
    }
}