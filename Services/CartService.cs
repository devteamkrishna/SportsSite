using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SportsSite.Data;
using SportsSite.Entity;
using SportsSite.IServices;
using SportsSite.Models;
using Umbraco.Cms.Core.Security;

namespace SportsSite.Services
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;
        private readonly IMemberManager _memberManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CartService(AppDbContext context, IMemberManager memberManager, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _memberManager = memberManager;
            _httpContextAccessor = httpContextAccessor;
        }

        #region Core Methods

        public async Task<List<CartItem>> GetCartAsync()
        {
            if (_memberManager.IsLoggedIn())
            {
                var member = await _memberManager.GetCurrentMemberAsync();
                if (member != null)
                {
                    return await GetMemberCart(member.Key);
                }
            }

            return GetGuestCart();
        }

        public async Task SaveCartAsync(List<CartItem> cart)
        {
            if (_memberManager.IsLoggedIn())
            {
                var member = await _memberManager.GetCurrentMemberAsync();
                if (member != null)
                {
                    await SaveMemberCart(member.Key, cart);
                    return;
                }
            }

            SaveGuestCart(cart);
        }

        #endregion

        #region Add/Update/Remove

        public async Task AddItemAsync(CartItem item)
        {
            var cart = await GetCartAsync();
            var existing = cart.FirstOrDefault(c => c.SKU == item.SKU && c.Size == item.Size && c.Color == item.Color);

            if (existing != null)
            {
                existing.Quantity += item.Quantity;
            }
            else
            {
                cart.Add(item);
            }

            await SaveCartAsync(cart);
        }

        public async Task UpdateItemAsync(string name, int quantity)
        {
            var cart = await GetCartAsync();
            var item = cart.FirstOrDefault(c => c.Name == name);

            if (item != null)
            {
                if (quantity > 0)
                    item.Quantity = quantity;
                else
                    cart.Remove(item);
            }

            await SaveCartAsync(cart);
        }

        public async Task RemoveItemAsync(string name)
        {
            var cart = await GetCartAsync();
            cart.RemoveAll(c => c.Name == name);
            await SaveCartAsync(cart);
        }

        #endregion

        #region Cart Info Helpers

        public async Task<int> GetCartCountAsync()
        {
            var cart = await GetCartAsync();
            return cart.Sum(c => c.Quantity);
        }

        public async Task<decimal> GetCartSubtotalAsync()
        {
            var cart = await GetCartAsync();
            return cart.Sum(c => c.Price * c.Quantity);
        }

        public async Task<string> GetCartJsonAsync()
        {
            var cart = await GetCartAsync();
            return JsonConvert.SerializeObject(cart);
        }

        #endregion

        #region Member Cart Methods

        public async Task<List<CartItem>> GetMemberCart(Guid memberId)
        {

            var items = await _context.MemberCart
                .Where(x => x.MemberId == memberId)
                .ToListAsync();

            return items.Select(x => new CartItem
            {
                SKU = x.SKU,
                Name = x.Name,
                Price = x.Price,
                Size = x.Size,
                Color = x.Color,
                Quantity = x.Quantity
            }).ToList();
        }

        public async Task SaveMemberCart(Guid memberId, List<CartItem> cart)
        {
            var existingItems = await _context.MemberCart
                .Where(x => x.MemberId == memberId)
                .ToListAsync();

            foreach (var item in cart)
            {
                var match = existingItems.FirstOrDefault(x =>
                    x.SKU == item.SKU &&
                    x.Size == item.Size &&
                    x.Color == item.Color);

                if (match != null)
                {
                    match.Quantity = item.Quantity;
                    match.Price = item.Price;
                    match.Name = item.Name;
                }
                else
                {
                    _context.MemberCart.Add(new MemberCart
                    {
                        MemberId = memberId,
                        SKU = item.SKU,
                        Name = item.Name,
                        Price = item.Price,
                        Size = item.Size,
                        Color = item.Color,
                        Quantity = item.Quantity
                    });
                }
            }

            var itemsToDelete = existingItems
                .Where(x => !cart.Any(c =>
                    c.SKU == x.SKU &&
                    c.Size == x.Size &&
                    c.Color == x.Color))
                .ToList();

            if (itemsToDelete.Any())
            {
                _context.MemberCart.RemoveRange(itemsToDelete);
            }

            await _context.SaveChangesAsync();
        }

        #endregion

        #region Guest Cart Methods
        public void SaveGuestCart(List<CartItem> cart)
        {
            var json = JsonConvert.SerializeObject(cart);
            _httpContextAccessor.HttpContext.Response.Cookies.Append("GuestCart", json, new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(7),
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict
            });
        }

        public List<CartItem> GetGuestCart()
        {
            var json = _httpContextAccessor.HttpContext.Request.Cookies["GuestCart"];
            return string.IsNullOrEmpty(json) ? new List<CartItem>() : JsonConvert.DeserializeObject<List<CartItem>>(json);
        }

        #endregion
    }
}
