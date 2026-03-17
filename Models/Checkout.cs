using SportsSite.Entity;

namespace SportsSite.Models
{
    public class Checkout
    {
       
    }
    public class ShippingModel
    {
        public string FullName { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public string Country { get; set; }
        public string Phone { get; set; }
    }

    public class BillingModel
    {
        public string FullName { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public string Country { get; set; }
        public string Phone { get; set; }
    }
    public class OrderSummaryViewModel
    {
        public ShippingModel Shipping { get; set; }
        public BillingModel Billing { get; set; }
        public List<CartItem> CartItems { get; set; } = new();
    }
    public class MyAccountDocModel
    {
        public List<Addresses> Addresses { get; set; }
        public List<Order> Orders { get; set; }
    }
    public class ProductQuickViewModel
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public decimal Price { get; set; }
        public bool IsWishlist { get; set; }
        public string? Sku { get; set; } 
        public string? Category { get; set; }
        public IEnumerable<string>? Sizes { get; set; }
        public IEnumerable<string>? Colors { get; set; }
    }
    public class MediaReference
    {
        public string? Key { get; set; }
        public string? MediaKey { get; set; }
    }
}
