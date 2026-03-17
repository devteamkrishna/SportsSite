using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace SportsSite.Entity
{
    public class MemberCart
    {
        [Key]
        public int Id { get; set; }
        public Guid MemberId { get; set; }
        public string? SKU { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
        public string? Size { get; set; }
        public string? Color { get; set; }
        public int Quantity { get; set; }
    }
}
