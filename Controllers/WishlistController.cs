using Microsoft.AspNetCore.Mvc;
using SportsSite.Entity;
using SportsSite.IServices;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Controllers;
using Newtonsoft.Json;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence;
using SportsSite.Models;
using static Umbraco.Cms.Core.Constants.HttpContext;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Models;
using static Umbraco.Cms.Core.Models.Property;
using Umbraco.Cms.Core;
using Newtonsoft.Json.Linq;

namespace SportsSite.Controllers
{
    public class WishlistController : SurfaceController
    {
        private readonly IWishlistService _wishlistService;
        private readonly IMemberManager _memberManager;
        private readonly IUmbracoHelperAccessor _umbracoHelperAccessor;
        private UmbracoHelper _umbracoHelper;
        private readonly IContentService _contentService;
        // 2. SurfaceController requires UmbracoContextAccessor in its base constructor
        public WishlistController(
            IUmbracoContextAccessor umbracoContextAccessor,
            IUmbracoDatabaseFactory databaseFactory,
            ServiceContext services,
            AppCaches appCaches,
            IProfilingLogger profilingLogger,
            IPublishedUrlProvider publishedUrlProvider,
            IWishlistService wishlistService,
            IMemberManager memberManager,
            IUmbracoHelperAccessor umbracoHelperAccessor,
             IContentService contentService
            )
            : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
        {
            _wishlistService = wishlistService;
            _memberManager = memberManager;
            _umbracoHelperAccessor = umbracoHelperAccessor;
            _contentService = contentService;
            // Get the actual helper instance
            if (_umbracoHelperAccessor.TryGetUmbracoHelper(out var helper))
            {
                _umbracoHelper = helper;
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<JsonResult> Add([FromForm] WishlistItemModel model)
        {
            var member = await _memberManager.GetCurrentMemberAsync();
            if (member == null)
                return Json(new { success = false, message = "User not logged in" });

            var item = new WishlistItems
            {
                MemberId = Convert.ToInt32(member.Id),
                ProductId = model.ProductId,
                ProductName = model.ProductName,
                ProductImageUrl = model.ProductImageUrl,
                DateAdded = DateTime.UtcNow
            };

            _wishlistService.AddItem(item);

            var productContent = _contentService.GetById(model.ProductId);
            if (productContent != null)
            {
                productContent.SetValue("isWishlist", true); // Make sure alias matches your doc type
                _contentService.SaveAndPublish(productContent);
            }
            return Json(new { success = true });
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<JsonResult> Remove([FromForm] WishlistItemModel model)
        {
            var member = await _memberManager.GetCurrentMemberAsync();
            if (member == null)
                return Json(new { success = false, message = "User not logged in" });

            _wishlistService.RemoveItem(Convert.ToInt32(member.Id), model.ProductId);
            var productContent = _contentService.GetById(model.ProductId);
            if (productContent != null)
            {
                productContent.SetValue("isWishlist", false); // Make sure alias matches your doc type
                _contentService.SaveAndPublish(productContent);
            }
            return Json(new { success = true });
        }
        [HttpGet]
        [Route("account/wishlist")]
        public async Task<IActionResult> Wishlist()
        {
            var contentNode = _umbracoHelper.ContentAtRoot().SelectMany(x => x.DescendantsOrSelf()).FirstOrDefault(x => x.ContentType.Alias == "wishlist");
            var member = await _memberManager.GetCurrentMemberAsync();
            if (member == null) return Redirect("/account/login");

            var wishlistItems = _wishlistService.GetItems(Convert.ToInt32(member.Id));

            var model = new WishlistViewModel(contentNode)
            {
                WishlistItems = wishlistItems
            };

            return View("Wishlist", model);
        }
        public async Task<bool> IsWishlisted(int productId)
        {
            var member = await _memberManager.GetCurrentMemberAsync();
            if (member == null) return false;

            return _wishlistService.IsWishlisted(Convert.ToInt32(member.Id), productId);
        }
        [HttpGet]
        public ActionResult GetQuickView(int id)
        {
            var product = _contentService.GetById(id);
            if (product == null)
                return Content("Product not found");

            var rawJson = product.GetValue<string>("productImage");
            var imageUrl = string.Empty;

            if (!string.IsNullOrWhiteSpace(rawJson))
            {
                var items = JsonConvert.DeserializeObject<JArray>(rawJson);
                var mediaKey = items?.FirstOrDefault()?["mediaKey"]?.ToString();

                if (Guid.TryParse(mediaKey, out var mediaGuid))
                {
                    var mediaItem = _umbracoHelper.Media(mediaGuid);
                    imageUrl = mediaItem?.Url();
                }
            }
            IEnumerable<string> sizes = Enumerable.Empty<string>(); // or just declare as 'var' later

            var json = product.GetValue<string>("sizesAvailable");
            if (!string.IsNullOrWhiteSpace(json))
            {
                var sizesArray = JsonConvert.DeserializeObject<JArray>(json);
                sizes = sizesArray?
                    .Select(s => s.ToString())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList(); // optional: convert to List<string> if needed
            }

            IEnumerable<string> colors = Enumerable.Empty<string>();
            var jsoncolors = product.GetValue<string>("colorsAvailable");
            if (!string.IsNullOrWhiteSpace(jsoncolors))
            {
                var colorsArray = JsonConvert.DeserializeObject<JArray>(jsoncolors);
                colors = colorsArray?
                    .Select(s => s.ToString())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList(); // optional: convert to List<string> if needed
            }

            var model = new ProductQuickViewModel
            {
                Name = product.Name,
                Description = product.GetValue<string>("description"),
                ImageUrl = imageUrl,
                Price = product.GetValue<decimal>("price"),
                IsWishlist = product.GetValue<bool>("isWishlist"),
                Sizes = sizes,
                Colors = colors
            };

            return PartialView("QuickView", model);
        }
    }
}
