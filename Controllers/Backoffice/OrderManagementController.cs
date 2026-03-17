using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Web.Common.Attributes;

namespace SportsSite.Controllers.Backoffice
{
    [PluginController("SportsSite")]
    [Authorize(Policy = "BackOfficeAccess")]
    public class OrderManagementController : Controller
    {
        [HttpGet]
        public IActionResult List()
        {
            return View("~/Views/BackOffice/OrderManagement/List.cshtml");
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            ViewBag.OrderId = id;
            return View("~/Views/BackOffice/OrderManagement/Edit.cshtml");
        }
    }
}

