using SportsSite.Entity;

namespace SportsSite.IServices
{
    public interface IWishlistService
    {
        void AddItem(WishlistItems item);
        void RemoveItem(int memberId, int productId);
        List<WishlistItems> GetItems(int memberId);
        bool IsWishlisted(int memberId, int productId);
    }
}
