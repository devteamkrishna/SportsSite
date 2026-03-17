using System.ComponentModel.DataAnnotations;

namespace SportsSite.Entity
{
    public class Order
    {
        public int Id { get; set; }

        // 🔗 Foreign Keys
        public int MemberId { get; set; }
        public int ShippingAddressId { get; set; }
        public int BillingAddressId { get; set; }

        // 📅 Order Info
        public DateTime CreatedAt { get; set; }
        public decimal TotalAmount { get; set; }

        // 💳 Payment Info
        public string? PaymentMethod { get; set; } // PayPal, COD
        public string? PaymentStatus { get; set; } // Paid, Pending, Cancelled

        // 🚚 Shipping Info
        public string OrderStatus { get; set; } = "Placed"; // Placed, Shipped, Delivered, Cancelled
        public DateTime? ShippedAt { get; set; }
        public string? TrackingNumber { get; set; }
        public string? CourierName { get; set; }

        // 📦 Shiprocket Integration
        public string? ShiprocketOrderId { get; set; }
        public string? ShiprocketStatus { get; set; }
        public string? ShiprocketShipmentId { get; set; }

        // 🧾 PayPal Integration
        public string? PayPalOrderId { get; set; }
        public string? PayPalCaptureId { get; set; }
        public string? PayPalPayerId { get; set; }
        public string? PayPalEmail { get; set; }
        public string? PayPalStatus { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; }
    }
}
