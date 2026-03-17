using Examine;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Core.Services;
using Microsoft.EntityFrameworkCore.Internal;
using Umbraco.Extensions;
using Umbraco.Cms.Core;

namespace SportsSite.config
{
    public class ProductValueSetBuilder : IValueSetBuilder<IContent>
    {
        private readonly IContentService _contentService;
        private readonly IUmbracoContextFactory _contextFactory;

        public ProductValueSetBuilder(IContentService contentService, IUmbracoContextFactory contextFactory)
        {
            _contentService = contentService;
            _contextFactory = contextFactory;
        }
        public IEnumerable<ValueSet> GetValueSets(params IContent[] items)
        {
            using var contextRef = _contextFactory.EnsureUmbracoContext();
            var umbracoContext = contextRef.UmbracoContext;

            foreach (var item in items)
            {
                if (item.ContentType.Alias != "product")
                    continue;

                var publishedContent = umbracoContext.Content?.GetById(item.Id);
                var categories = publishedContent?.Value<IEnumerable<IPublishedContent>>("category");
                var categoryNames = categories?.Select(c => c.Name).ToArray() ?? Array.Empty<string>();
                
                // Get available colors and sizes
                var colorsAvailable = publishedContent?.Value<IEnumerable<string>>("colorsAvailable") ?? Enumerable.Empty<string>();
                var sizesAvailable = publishedContent?.Value<IEnumerable<string>>("sizesAvailable") ?? Enumerable.Empty<string>();
                
                // Index all available colors and sizes as space-separated lowercase strings
                var colorNames = colorsAvailable.Select(c => c?.ToLowerInvariant() ?? "").Where(c => !string.IsNullOrEmpty(c));
                var sizeNames = sizesAvailable.Select(s => s?.ToLowerInvariant() ?? "").Where(s => !string.IsNullOrEmpty(s));
                
                var values = new Dictionary<string, object?>
                {
                    ["nodeName"] = item.Name?.ToLowerInvariant() ?? "",
                    ["productName"] = item.GetValue("productName")?.ToString()?.ToLowerInvariant() ?? "",
                    ["description"] = item.GetValue("description")?.ToString()?.ToLowerInvariant() ?? "",
                    ["category"] = string.Join(" ", categoryNames.Select(n => n?.ToLowerInvariant() ?? "")), // Index category names as space-separated lowercase string
                    ["price"] = item.GetValue("price"),
                    ["color"] = string.Join(" ", colorNames), // Index all available colors
                    ["size"] = string.Join(" ", sizeNames), // Index all available sizes
                    ["url"] = publishedContent?.Url() ?? "",
                    ["nodeTypeAlias"] = "product" // Ensure this is indexed for filtering
                };

                yield return new ValueSet(item.Id.ToString(), "product", values);
            }
        }
    }
}
