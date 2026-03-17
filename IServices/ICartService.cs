using SportsSite.Models;

namespace SportsSite.IServices
{
    public interface ICartService
    {
        Task<List<CartItem>> GetCartAsync();
        Task SaveCartAsync(List<CartItem> cart);
        Task<List<CartItem>> GetMemberCart(Guid memberId);
        Task SaveMemberCart(Guid memberId, List<CartItem> cart);
        List<CartItem> GetGuestCart();
        void SaveGuestCart(List<CartItem> cart);
        Task AddItemAsync(CartItem item);
        Task UpdateItemAsync(string name, int quantity);
        Task RemoveItemAsync(string name);
        Task<string> GetCartJsonAsync();
        Task<decimal> GetCartSubtotalAsync();
        Task<int> GetCartCountAsync();
    }
}
