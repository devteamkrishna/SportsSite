using Microsoft.EntityFrameworkCore;
using SportsSite.Entity;

namespace SportsSite.Data
{
    public class AppDbContext :DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<ContactSubmission> ContactSubmissions { get; set; }
        public DbSet<Addresses> Addresses { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<WishlistItems> WishlistItems { get; set; }
        public DbSet<ShipEngineLog> ShipEngineLogs { get; set; }

        public DbSet<MemberCart> MemberCart { get; set; }
    }
}

