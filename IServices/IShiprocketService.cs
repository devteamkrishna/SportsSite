using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SportsSite.Entity;
using SportsSite.Models;

namespace SportsSite.IServices
{
    public interface IShiprocketService
    {
        Task<JObject> CreateShipmentAsync(Order order, Addresses shipping, List<OrderItem> items);
        string MapShiprocketStatus(string shiprocketStatus);
        Task<string> GetOrderStatusAsync(string shiprocketOrderId);
        Task<JObject> AssignAwbAsync(string shipmentId);
    }
}
