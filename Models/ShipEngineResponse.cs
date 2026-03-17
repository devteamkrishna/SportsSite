using Newtonsoft.Json.Linq;

namespace SportsSite.Models
{
    public class ShipEngineResponse
    {
        public bool Success { get; set; }
        public string? ShipmentId { get; set; }
        public string? TrackingNumber { get; set; }
        public string? CourierName { get; set; }
        public string? LabelUrl { get; set; }
        public string? ErrorMessage { get; set; }
        public JObject? RawResponse { get; set; }
    }
}

