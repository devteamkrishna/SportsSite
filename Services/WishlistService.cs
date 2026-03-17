using SportsSite.Data;
using SportsSite.Entity;
using SportsSite.IServices;

namespace SportsSite.Services
{
    public class WishlistService : IWishlistService
    {
        private readonly AppDbContext _context;
        public WishlistService(AppDbContext context)
        {
            _context = context;
        }

        public void AddItem(WishlistItems item)
        {
            if (!_context.WishlistItems.Any(w => w.MemberId == item.MemberId && w.ProductId == item.ProductId))
            {
                item.DateAdded = DateTime.UtcNow;
                _context.WishlistItems.Add(item);
                _context.SaveChanges();
            }
        }

        public void RemoveItem(int memberId, int productId)
        {
            var item = _context.WishlistItems.FirstOrDefault(w => w.MemberId == memberId && w.ProductId == productId);
            if (item != null)
            {
                _context.WishlistItems.Remove(item);
                _context.SaveChanges();
            }
        }

        public List<WishlistItems> GetItems(int memberId)
        {
            return _context.WishlistItems.Where(w => w.MemberId == memberId).ToList();
        }
        public bool IsWishlisted(int memberId, int productId)
        {
            return _context.WishlistItems.Any(w => w.MemberId == memberId && w.ProductId == productId);
        }
    }
}
