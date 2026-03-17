using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Examine;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Examine.Lucene.Search;
using Umbraco.Cms.Core;

namespace SportsSite.config
{
    public class ExamineIndexComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Register the ConfigureOptions class so our LuceneDirectoryIndexOptions are applied
            builder.Services.ConfigureOptions<ConfigureExternalIndexOptions>();
            builder.Services.ConfigureOptions<ConfigureExamineSearchers>();
            builder.Services.RemoveAll<IValueSetBuilder<IContent>>();
            builder.Services.AddSingleton<IValueSetBuilder<IContent>, ProductValueSetBuilder>();
            // ✅ PostConfigure to ensure searcher setup is applied after initialization
            builder.Services.PostConfigure<LuceneSearchOptions>(Constants.UmbracoIndexes.ExternalIndexName, options =>
            {
                options.AllowLeadingWildcard = true;
                options.FuzzyMinSim = 0.6f;
                options.EnablePositionIncrements = true;
            });
        }
    }
}
