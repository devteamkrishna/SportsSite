using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace SportsSite.Models
{
    public class MyAccountViewModel : ContentModel
    {
        public MyAccountViewModel(IPublishedContent content) : base(content) { }
        // Custom data (from DB, API, etc.)
        public MyAccountDocModel AccountData { get; set; }
    }
}
