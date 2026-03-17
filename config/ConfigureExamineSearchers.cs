using Examine;
using Examine.Lucene.Search;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;

namespace SportsSite.config
{
    // Note: use LuceneSearchOptions (the correct type in Umbraco 13+)
    public class ConfigureExamineSearchers : IConfigureNamedOptions<LuceneSearchOptions>
    {
        public void Configure(string name, LuceneSearchOptions options)
        {
            if (!name.Equals(Constants.UmbracoIndexes.ExternalIndexName, System.StringComparison.OrdinalIgnoreCase))
                return;

            options.AllowLeadingWildcard = true;    
            options.FuzzyMinSim = 0.7f;             
            options.EnablePositionIncrements = true; 
        }
        public void Configure(LuceneSearchOptions options)
            => Configure(string.Empty, options);
    }
}
