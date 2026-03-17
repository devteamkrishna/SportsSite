using Examine;
using Examine.Lucene;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;

namespace SportsSite.config
{
    public class ConfigureExternalIndexOptions : IConfigureNamedOptions<LuceneDirectoryIndexOptions>
    {
        public void Configure(string name, LuceneDirectoryIndexOptions options)
        {
            // Only apply to the External index
            if (!name.Equals(Constants.UmbracoIndexes.ExternalIndexName, System.StringComparison.OrdinalIgnoreCase))
                return;

            // Set the 'price' field to be treated as a double (numeric)
            options.FieldDefinitions.AddOrUpdate(new FieldDefinition("price", FieldDefinitionTypes.Double));

            // Optional: ensure category and description are present as text/fulltext fields
            options.FieldDefinitions.AddOrUpdate(new FieldDefinition("productName", FieldDefinitionTypes.FullText));
            options.FieldDefinitions.AddOrUpdate(new FieldDefinition("category", FieldDefinitionTypes.FullText));
            options.FieldDefinitions.AddOrUpdate(new FieldDefinition("description", FieldDefinitionTypes.FullText));
            options.FieldDefinitions.AddOrUpdate(new FieldDefinition("size", FieldDefinitionTypes.FullText));
            options.FieldDefinitions.AddOrUpdate(new FieldDefinition("color", FieldDefinitionTypes.FullText));
        }

        // Not used in named options scenario but required by interface
        public void Configure(LuceneDirectoryIndexOptions options)
            => Configure(string.Empty, options);
    }
}
