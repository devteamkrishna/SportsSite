using System;
using System.Collections.Generic;
using System.Linq;
using Examine;
using Examine.Search;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Controllers;

namespace SportsSite.Controllers
{
    [ApiController]
    [Route("api")]
    public class SearchApiController : UmbracoApiController
    {
        private readonly IExamineManager _examineManager;
        private readonly IUmbracoContextFactory _umbracoContextFactory;
        private readonly ILogger<SearchApiController> _logger;

        public SearchApiController(IExamineManager examineManager, IUmbracoContextFactory umbracoContextFactory, ILogger<SearchApiController> logger)
        {
            _examineManager = examineManager;
            _umbracoContextFactory = umbracoContextFactory;
            _logger = logger;
        }

        // GET /api/search?keyword=shoes&category=men&minPrice=50&maxPrice=200&color=black&size=large
        [HttpGet("search")]
        public IActionResult Search([FromQuery] string keyword = "", [FromQuery] string category = "", [FromQuery] decimal? minPrice = null, [FromQuery] decimal? maxPrice = null, [FromQuery] string color = "", [FromQuery] string size = "")
        {
            try
            {
                if (string.Equals(category, "All Categories", StringComparison.OrdinalIgnoreCase))
                {
                    category = string.Empty;
                }

                if (!_examineManager.TryGetIndex("ExternalIndex", out var index))
                {
                    return BadRequest(new { error = "Search index not found. Please rebuild the Examine index in Umbraco backoffice." });
                }

                var searcher = index.Searcher;
                var query = searcher.CreateQuery("content");
                IBooleanOperation op;

                // Normalize keyword to lowercase for case-insensitive search
                var normalizedKeyword = !string.IsNullOrWhiteSpace(keyword) ? keyword.Trim().ToLowerInvariant() : string.Empty;
                var normalizedCategory = !string.IsNullOrWhiteSpace(category) ? category.Trim().ToLowerInvariant() : string.Empty;
                var normalizedColor = !string.IsNullOrWhiteSpace(color) ? color.Trim().ToLowerInvariant() : string.Empty;
                var normalizedSize = !string.IsNullOrWhiteSpace(size) ? size.Trim().ToLowerInvariant() : string.Empty;

                // Build keyword search query - case-insensitive and partial-match friendly
                if (!string.IsNullOrWhiteSpace(normalizedKeyword))
                {
                    // Use GroupedOr for better field matching
                    // This searches across multiple fields with wildcard support
                    var searchTerm = normalizedKeyword + "*";
                    
                    // Try multiple search approaches
                    op = query
                        .GroupedOr(new[] { "nodeName", "productName", "description", "category", "size", "color" }, searchTerm)
                        .Or()
                        .GroupedOr(new[] { "nodeName", "productName", "description", "category", "size", "color" }, normalizedKeyword);
                    
                    _logger.LogInformation("Executing search for keyword: {Keyword}", normalizedKeyword);
                }
                else
                {
                    // No keyword => start from all docs using a native match-all
                    op = query.NativeQuery("*:*");
                }

                // Filter by category (case-insensitive partial match)
                // This works whether or not there's a keyword
                if (!string.IsNullOrWhiteSpace(normalizedCategory))
                {
                    // Search for category name within the indexed category field
                    // Use wildcard for partial matching (e.g., "uniform" matches "Uniforms")
                    op = op.And().GroupedOr(new[] { "category" }, normalizedCategory + "*");
                    
                    _logger.LogInformation("Filtering by category: {Category}", normalizedCategory);
                }

                // Filter by price range
                if (minPrice.HasValue && maxPrice.HasValue)
                {
                    op = op.And().RangeQuery<double>(new[] { "price" }, (double)minPrice.Value, (double)maxPrice.Value);
                }
                else if (minPrice.HasValue)
                {
                    op = op.And().RangeQuery<double>(new[] { "price" }, (double)minPrice.Value, double.MaxValue);
                }
                else if (maxPrice.HasValue)
                {
                    op = op.And().RangeQuery<double>(new[] { "price" }, 0, (double)maxPrice.Value);
                }

                // Filter by color (case-insensitive partial match)
                if (!string.IsNullOrWhiteSpace(normalizedColor))
                {
                    op = op.And().GroupedOr(new[] { "color" }, normalizedColor + "*");
                    _logger.LogInformation("Filtering by color: {Color}", normalizedColor);
                }

                // Filter by size (case-insensitive partial match)
                if (!string.IsNullOrWhiteSpace(normalizedSize))
                {
                    op = op.And().GroupedOr(new[] { "size" }, normalizedSize + "*");
                    _logger.LogInformation("Filtering by size: {Size}", normalizedSize);
                }

                // Restrict to product documents only
                op = op.And().Field("nodeTypeAlias", "product");

                // Execute query
                var results = op.Execute();
                
                _logger.LogInformation("Search query executed. Keyword: {Keyword}, Category: {Category}, Results: {Count}", 
                    normalizedKeyword, normalizedCategory, results.Count());

                // Convert results to list of IDs
                var items = results.Select(r =>
                {
                    // Examine returns string IDs, convert to int for GetById
                    if (int.TryParse(r.Id, out int id))
                    {
                        return new { id = id };
                    }
                    return null;
                })
                .Where(x => x != null)
                .ToList();

                // If no results from Examine, try fallback search using Umbraco Content directly
                // Trigger fallback if: no results AND (has keyword OR has category filter OR has color filter OR has size filter)
                if (items.Count == 0 && (!string.IsNullOrWhiteSpace(normalizedKeyword) || !string.IsNullOrWhiteSpace(normalizedCategory) || !string.IsNullOrWhiteSpace(normalizedColor) || !string.IsNullOrWhiteSpace(normalizedSize)))
                {
                    _logger.LogWarning("Examine search returned no results, trying fallback content search. Keyword: {Keyword}, Category: {Category}, Color: {Color}, Size: {Size}", 
                        normalizedKeyword, normalizedCategory, normalizedColor, normalizedSize);
                    var fallbackResults = FallbackContentSearch(normalizedKeyword, normalizedCategory, minPrice, maxPrice, normalizedColor, normalizedSize);
                    items = fallbackResults.Select(x => new { id = (int)x.id }).ToList();
                }

                _logger.LogInformation("Search returned {Count} product IDs", items.Count);
                return Ok(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing search query. Keyword: {Keyword}, Category: {Category}", keyword, category);
                return StatusCode(500, new { error = "Search error occurred", message = ex.Message });
            }
        }

        // Fallback search using Umbraco Content directly (when Examine fails)
        private List<dynamic> FallbackContentSearch(string normalizedKeyword, string normalizedCategory, decimal? minPrice, decimal? maxPrice, string normalizedColor = "", string normalizedSize = "")
        {
            try
            {
                using var cref = _umbracoContextFactory.EnsureUmbracoContext();
                var content = cref.UmbracoContext.Content;
                
                if (content == null)
                    return new List<dynamic>();

                // Get all products
                var allProducts = content.GetAtRoot()
                    .SelectMany(root => root.DescendantsOrSelf())
                    .Where(x => x.ContentType.Alias == "product")
                    .ToList();

                _logger.LogInformation("Fallback search found {Count} products in content tree", allProducts.Count);

                var matchingProducts = allProducts.Where(p =>
                {
                    // If keyword is provided, search in name, productName, and description
                    if (!string.IsNullOrWhiteSpace(normalizedKeyword))
                    {
                        var name = (p.Name ?? "").ToLowerInvariant();
                        var productName = (p.Value<string>("productName") ?? "").ToLowerInvariant();
                        var description = (p.Value<string>("description") ?? "").ToLowerInvariant();
                        
                        var matchesKeyword = name.Contains(normalizedKeyword) ||
                                            productName.Contains(normalizedKeyword) ||
                                            description.Contains(normalizedKeyword);

                        if (!matchesKeyword)
                            return false;
                    }

                    // Filter by category if specified (works with or without keyword)
                    if (!string.IsNullOrWhiteSpace(normalizedCategory))
                    {
                        var categoryMatches = false;
                        
                        // Method 1: Check if product has category property assigned
                        var categories = p.Value<IEnumerable<IPublishedContent>>("category");
                        if (categories != null && categories.Any())
                        {
                            categoryMatches = categories.Any(c => 
                            {
                                var catName = (c.Name ?? "").ToLowerInvariant();
                                return catName == normalizedCategory || catName.Contains(normalizedCategory);
                            });
                        }
                        
                        // Method 2: Check if product is a child of a category page with matching name
                        // This handles products that are organized as children of category pages
                        if (!categoryMatches)
                        {
                            var parent = p.Parent;
                            while (parent != null && !categoryMatches)
                            {
                                if (parent.ContentType.Alias == "productCategory")
                                {
                                    var parentName = (parent.Name ?? "").ToLowerInvariant();
                                    if (parentName == normalizedCategory || parentName.Contains(normalizedCategory))
                                    {
                                        categoryMatches = true;
                                        break;
                                    }
                                }
                                parent = parent.Parent;
                            }
                        }
                        
                        if (!categoryMatches)
                            return false;
                    }

                    // Filter by price if specified
                    var price = p.Value<decimal?>("price") ?? 0m;
                    if (minPrice.HasValue && price < minPrice.Value)
                        return false;
                    if (maxPrice.HasValue && price > maxPrice.Value)
                        return false;

                    // Filter by color if specified
                    if (!string.IsNullOrWhiteSpace(normalizedColor))
                    {
                        var colorsAvailable = p.Value<IEnumerable<string>>("colorsAvailable") ?? Enumerable.Empty<string>();
                        var colorMatches = colorsAvailable.Any(c => 
                            (c ?? "").ToLowerInvariant().Contains(normalizedColor));
                        
                        if (!colorMatches)
                            return false;
                    }

                    // Filter by size if specified
                    if (!string.IsNullOrWhiteSpace(normalizedSize))
                    {
                        var sizesAvailable = p.Value<IEnumerable<string>>("sizesAvailable") ?? Enumerable.Empty<string>();
                        var sizeMatches = sizesAvailable.Any(s => 
                            (s ?? "").ToLowerInvariant().Contains(normalizedSize));
                        
                        if (!sizeMatches)
                            return false;
                    }

                    return true;
                })
                .Select(p => new { id = p.Id })
                .Cast<dynamic>()
                .ToList();

                _logger.LogInformation("Fallback search returned {Count} matching products", matchingProducts.Count);
                return matchingProducts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in fallback content search");
                return new List<dynamic>();
            }
        }

        // GET /api/debug/search?keyword=hakama
        // Debug endpoint to see what's in the index
        [HttpGet("debug/search")]
        public IActionResult DebugSearch([FromQuery] string keyword = "")
        {
            try
            {
                if (!_examineManager.TryGetIndex("ExternalIndex", out var index))
                {
                    return BadRequest(new { error = "Search index not found" });
                }

                var searcher = index.Searcher;
                
                // Get all products first
                var allProducts = searcher.CreateQuery("content")
                    .Field("nodeTypeAlias", "product")
                    .Execute();

                var productDetails = allProducts.Take(10).Select(r =>
                {
                    var nodeName = r.GetValues("nodeName")?.FirstOrDefault() ?? "";
                    var productName = r.GetValues("productName")?.FirstOrDefault() ?? "";
                    var description = r.GetValues("description")?.FirstOrDefault() ?? "";
                    
                    return new
                    {
                        id = r.Id,
                        nodeName = nodeName,
                        productName = productName,
                        description = !string.IsNullOrEmpty(description) && description.Length > 50 
                            ? description.Substring(0, 50) 
                            : description ?? "",
                        hasKeyword = !string.IsNullOrWhiteSpace(keyword) && 
                            (nodeName?.Contains(keyword.ToLowerInvariant()) == true ||
                             productName?.Contains(keyword.ToLowerInvariant()) == true ||
                             description?.Contains(keyword.ToLowerInvariant()) == true)
                    };
                }).ToList();

                // Try the actual search
                var normalizedKeyword = !string.IsNullOrWhiteSpace(keyword) ? keyword.Trim().ToLowerInvariant() : "";
                var searchResults = new List<object>();
                
                if (!string.IsNullOrWhiteSpace(normalizedKeyword))
                {
                    var searchQuery = searcher.CreateQuery("content");
                    var wildcardTerm = normalizedKeyword + "*";
                    
                    var results = searchQuery
                        .GroupedOr(new[] { "nodeName", "productName", "description", "category", "size", "color" }, wildcardTerm)
                        .And()
                        .Field("nodeTypeAlias", "product")
                        .Execute();

                    searchResults = results.Select(r => (object)new
                    {
                        id = r.Id,
                        nodeName = r.GetValues("nodeName")?.FirstOrDefault() ?? "",
                        productName = r.GetValues("productName")?.FirstOrDefault() ?? ""
                    }).ToList();
                }

                return Ok(new
                {
                    totalProductsInIndex = allProducts.Count(),
                    sampleProducts = productDetails,
                    searchKeyword = normalizedKeyword,
                    searchResults = searchResults,
                    searchResultCount = searchResults.Count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        // GET /api/GetById?id=1234
        [HttpGet("GetById")]
        public IActionResult GetById([FromQuery] int id)
        {
            using var cref = _umbracoContextFactory.EnsureUmbracoContext();
            var content = cref.UmbracoContext.Content.GetById(id);
            if (content == null)
            {
                return NotFound();
            }

            var image = content.Value<IPublishedContent>("productImage");
            var imageUrl = image?.Url();
            var price = content.Value<decimal?>("price") ?? 0m;
            var name = content.Name;
            var category = content.Value<string>("category");

            return Ok(new
            {
                id,
                name,
                category,
                price,
                productImage = new { url = imageUrl }
            });
        }
    }
}


