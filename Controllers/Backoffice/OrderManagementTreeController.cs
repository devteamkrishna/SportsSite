using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.Trees;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Events;

namespace SportsSite.Controllers.Backoffice
{
    [Tree(Constants.Applications.Settings, "orders", TreeTitle = "Orders", TreeUse = TreeUse.Main)]
    public class OrderManagementTreeController : TreeController
    {
        private readonly IMenuItemCollectionFactory _menuItemCollectionFactory;

        public OrderManagementTreeController(
            ILocalizedTextService localizedTextService,
            UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection,
            IEventAggregator eventAggregator,
            IMenuItemCollectionFactory menuItemCollectionFactory)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            _menuItemCollectionFactory = menuItemCollectionFactory;
        }

        protected override ActionResult<TreeNode>? CreateRootNode(FormCollection queryStrings)
        {
            var rootResult = base.CreateRootNode(queryStrings);
            if (rootResult?.Value != null)
            {
                rootResult.Value.Icon = "icon-box";
                rootResult.Value.HasChildren = false;
                rootResult.Value.RoutePath = $"{Constants.Applications.Settings}/orders/list";
                rootResult.Value.AdditionalData.Add("viewPath", "/App_Plugins/OrderManagement/views/list.html");
                rootResult.Value.MenuUrl = null;
            }
            return rootResult;
        }

        protected override ActionResult<MenuItemCollection> GetMenuForNode(string id, FormCollection queryStrings)
        {
            var menu = _menuItemCollectionFactory.Create();
            return menu;
        }

        protected override ActionResult<TreeNodeCollection> GetTreeNodes(string id, FormCollection queryStrings)
        {
            // Return empty collection as we're using a single view
            return new TreeNodeCollection();
        }
    }
}

