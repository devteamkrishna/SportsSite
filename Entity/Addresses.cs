using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace SportsSite.Entity
{
    public class Addresses
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Required]
        [MaxLength(50)]
        public string Type { get; set; }  // e.g. "Shipping" or "Billing"

        [MaxLength(100)]
        public string? Label { get; set; }  // e.g. "Home", "Office"

        [Required]
        [MaxLength(150)]
        public string FullName { get; set; }

        [MaxLength(150)]
        public string? LastName { get; set; }

        [Required]
        [MaxLength(255)]
        public string Address { get; set; }

        [MaxLength(255)]
        public string? Address2 { get; set; }

        [Required]
        [MaxLength(100)]
        public string City { get; set; }

        [Required]
        [MaxLength(100)]
        public string State { get; set; }

        [Required]
        [MaxLength(20)]
        public string Zip { get; set; }

        [MaxLength(100)]
        public string? Country { get; set; } = "India";

        [MaxLength(150)]
        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        [MaxLength(20)]
        public string Phone { get; set; }

        public bool IsDefault { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

}
