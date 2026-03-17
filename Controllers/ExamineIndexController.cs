using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Web.Common.Controllers;
using Examine;
using Umbraco.Cms.Infrastructure.Examine;

namespace SportsSite.Controllers
{
    /// <summary>
    /// Controller to rebuild Examine indexes programmatically
    /// Access via: /umbraco/api/examineindex/rebuild
    /// </summary>
    [ApiController]
    [Route("umbraco/api/[controller]")]
    public class ExamineIndexController : UmbracoApiController
    {
        private readonly IExamineManager _examineManager;

        public ExamineIndexController(IExamineManager examineManager)
        {
            _examineManager = examineManager;
        }

        /// <summary>
        /// Rebuild the ExternalIndex
        /// GET /umbraco/api/examineindex/rebuild
        /// </summary>
        [HttpGet("rebuild")]
        public IActionResult RebuildIndex()
        {
            try
            {
                if (!_examineManager.TryGetIndex(Constants.UmbracoIndexes.ExternalIndexName, out var index))
                {
                    return BadRequest(new { error = "ExternalIndex not found" });
                }

                // Check if index is available
                if (index is not IIndex indexImpl)
                {
                    return BadRequest(new { error = "Index is not available for rebuilding" });
                }

                // Rebuild the index
                indexImpl.CreateIndex();

                return Ok(new { 
                    success = true, 
                    message = "ExternalIndex rebuild started. This may take a few minutes.",
                    indexName = Constants.UmbracoIndexes.ExternalIndexName
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to rebuild index", message = ex.Message });
            }
        }

        /// <summary>
        /// Get index status
        /// GET /umbraco/api/examineindex/status
        /// </summary>
        [HttpGet("status")]
        public IActionResult GetIndexStatus()
        {
            try
            {
                if (!_examineManager.TryGetIndex(Constants.UmbracoIndexes.ExternalIndexName, out var index))
                {
                    return BadRequest(new { error = "ExternalIndex not found" });
                }

                var searcher = index.Searcher;
                var totalDocs = searcher.CreateQuery().All().Execute().Count();

                return Ok(new
                {
                    indexName = Constants.UmbracoIndexes.ExternalIndexName,
                    isAvailable = index != null,
                    totalDocuments = totalDocs,
                    message = $"Index contains {totalDocs} documents"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to get index status", message = ex.Message });
            }
        }
    }
}

