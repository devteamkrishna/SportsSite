using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Core.Models.PublishedContent;
using Microsoft.AspNetCore.Mvc;

public class SearchController : Umbraco.Cms.Web.Common.Controllers.UmbracoController
{
    private readonly IUmbracoContextAccessor _umbracoContextAccessor;

    public SearchController(IUmbracoContextAccessor umbracoContextAccessor)
    {
        _umbracoContextAccessor = umbracoContextAccessor;
    }

    public IActionResult Index()
    {
        // Get root content node to provide model
        IPublishedContent model = null;
        if (_umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext))
        {
            model = umbracoContext.Content.GetAtRoot()?.FirstOrDefault();
        }

        // Pass the model to the view
        return View("Search", model);
    }
}
