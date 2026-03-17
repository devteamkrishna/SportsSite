using System.ComponentModel.DataAnnotations;

namespace SportsSite.Entity
{
    public class WishlistItems
    {
        [Key]
        public int Id { get; set; }
        public int MemberId { get; set; }
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductImageUrl { get; set; }
        public DateTime DateAdded { get; set; } = DateTime.UtcNow;
    }
}
