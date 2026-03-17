using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Sections;

namespace SportsSite.config
{
    public class OrderManagementComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Register the custom section
            builder.Sections().Append<OrderManagementSection>();
        }
    }

    public class OrderManagementSection : ISection
    {
        public string Alias => "orderManagement";
        public string Name => "Order Management";
    }
}

