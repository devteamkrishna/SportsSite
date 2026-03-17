using SportsSite.Entity;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace SportsSite.Models
{
    public class WishlistItemModel
    {
        public int Id { get; set; }
        public int MemberId { get; set; } 
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductImageUrl { get; set; }
        public DateTime DateAdded { get; set; }
    }
    public class WishlistViewModel : ContentModel
    {
        public WishlistViewModel(IPublishedContent content) : base(content) { }
        public List<WishlistItems> WishlistItems { get; set; }
    }
}
