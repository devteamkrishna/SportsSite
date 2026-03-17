using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SportsSite.Models;
using System.Collections.Generic;
using System.Linq;
using SportsSite.Entity;
using SportsSite.IServices;
using SportsSite.Data;
using Umbraco.Cms.Core.Security;

namespace SportsSite.Services
{
    public class ShiprocketService : IShiprocketService
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _http;
        private readonly IMemberManager _memberManager;

        public ShiprocketService(IConfiguration config, AppDbContext context, IMemberManager memberManager)
        {
            _config = config;
            _http = new HttpClient();
            _memberManager = memberManager;
        }

        private async Task<string> GetTokenAsync()
        {
            var email = _config["Shiprocket:Email"];
            var password = _config["Shiprocket:Password"];

            var payload = new { email, password };
            var response = await _http.PostAsync(
                $"{_config["Shiprocket:BaseUrl"]}/external/auth/login",
                new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json")
            );

            var json = await response.Content.ReadAsStringAsync();
            var token = JObject.Parse(json)["token"]?.ToString();
            return token;
        }

        public async Task<JObject> CreateShipmentAsync(Order order, Addresses shipping, List<OrderItem> items)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var member = await _memberManager.GetCurrentMemberAsync();
            var memberEmail = member?.Email ?? "noreply@example.com";

            // 🔹 Build Shipment Payload
            var shipmentPayload = new
            {
                order_id = order.Id.ToString(),
                order_date = DateTime.UtcNow.ToString("dd-MM-yyyy"),
                pickup_location = "Office",
                comment = "",
                reseller_name = "",
                company_name = "",

                // 🧾 Billing
                billing_customer_name = shipping.FullName ?? "Customer",
                billing_last_name = shipping.LastName ?? "",
                billing_address = shipping.Address ?? "",
                billing_address_2 = shipping.Address2 ?? "",
                billing_isd_code = "+91",
                billing_city = shipping.City ?? "",
                billing_pincode = shipping.Zip ?? "",
                billing_state = shipping.State ?? "",
                billing_country = string.IsNullOrEmpty(shipping.Country) ? "India" : shipping.Country,
                billing_email = shipping.Email ?? memberEmail,
                billing_phone = shipping.Phone ?? "9999999999",
                billing_alternate_phone = "",

                // 📦 Shipping
                shipping_is_billing = false,
                shipping_customer_name = shipping.FullName ?? "Customer",
                shipping_last_name = shipping.LastName ?? "",
                shipping_address = shipping.Address ?? "",
                shipping_address_2 = shipping.Address2 ?? "",
                shipping_city = shipping.City ?? "",
                shipping_pincode = shipping.Zip ?? "",
                shipping_state = shipping.State ?? "",
                shipping_country = string.IsNullOrEmpty(shipping.Country) ? "India" : shipping.Country,
                shipping_email = shipping.Email ?? memberEmail,
                shipping_phone = shipping.Phone ?? "9999999999",

                // 🛒 Items
                order_items = items.Select(i => new
                {
                    name = i.Name,
                    sku = string.IsNullOrEmpty(i.SKU) ? $"sku_{i.Id}" : i.SKU,
                    units = i.Quantity,
                    selling_price = i.Price,
                    discount = 0,
                    tax = 0,
                    hsn = ""
                }).ToList(),

                // 💰 Payment & totals
                payment_method = (order.PaymentMethod == "Prepaid" || order.PaymentMethod == "PayPal") ? "Prepaid" : "COD",
                shipping_charges = 0,
                giftwrap_charges = 0,
                transaction_charges = 0,
                total_discount = 0,
                sub_total = order.TotalAmount,

                // 📦 Dimensions
                length = 10,
                breadth = 10,
                height = 5,
                weight = 1.5,

                // 🧾 Optional fields
                ewaybill_no = "",
                customer_gstin = "",
                invoice_number = $"INV-{order.Id}",

                // ✅ Required by Shiprocket (ESSENTIALS / NON ESSENTIALS)
                order_type = "NON ESSENTIALS"
            };

            // 🔹 Send request to Shiprocket
            var content = new StringContent(JsonConvert.SerializeObject(shipmentPayload), Encoding.UTF8, "application/json");
            var response = await _http.PostAsync("https://apiv2.shiprocket.in/v1/external/orders/create/adhoc", content);

            var responseContent = await response.Content.ReadAsStringAsync();
            return JObject.Parse(responseContent);
        }


        public async Task<string> GetOrderStatusAsync(string shiprocketOrderId)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _http.GetAsync($"{_config["Shiprocket:BaseUrl"]}/external/orders/show/{shiprocketOrderId}");
            var json = await response.Content.ReadAsStringAsync();
            var status = JObject.Parse(json)["order_status"]?.ToString();
            return status;
        }
        public async Task<JObject> TrackShipmentAsync(string shipmentId)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _http.GetAsync($"{_config["Shiprocket:BaseUrl"]}/external/courier/track/{shipmentId}");
            var json = await response.Content.ReadAsStringAsync();
            return JObject.Parse(json);
        }
        public async Task<JObject> SchedulePickupAsync(string orderId)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var payload = new { order_id = orderId };
            var response = await _http.PostAsync(
                $"{_config["Shiprocket:BaseUrl"]}/external/courier/generate/pickup",
                new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json")
            );

            var json = await response.Content.ReadAsStringAsync();
            return JObject.Parse(json);
        }
        public async Task<JObject> CancelShipmentAsync(string orderId)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _http.PostAsync(
                $"{_config["Shiprocket:BaseUrl"]}/external/orders/cancel/{orderId}",
                null
            );

            var json = await response.Content.ReadAsStringAsync();
            return JObject.Parse(json);
        }
        public async Task<byte[]> DownloadLabelAsync(string orderId)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _http.GetAsync($"{_config["Shiprocket:BaseUrl"]}/external/orders/print/{orderId}");
            return await response.Content.ReadAsByteArrayAsync(); // PDF or label
        }
        public string MapShiprocketStatus(string shiprocketStatus)
        {
            if (string.IsNullOrWhiteSpace(shiprocketStatus))
                return "Unknown";

            return shiprocketStatus.Trim().ToLower() switch
            {
                "in process" => "Processing",
                "confirmed" => "Confirmed",
                "ready to ship" => "Ready to Ship",
                "pickup scheduled" => "Pickup Scheduled",
                "picked up" => "Picked Up",
                "manifest generated" => "Manifest Generated",
                "shipped" => "Shipped",
                "in transit" => "In Transit",
                "out for delivery" => "Out for Delivery",
                "delivered" => "Delivered",
                "cancelled" => "Cancelled",
                "rto initiated" => "Return Initiated",
                "rto delivered" => "Returned",
                _ => "Unknown"
            };
        }
        public async Task<JObject> AssignAwbAsync(string shipmentId)
        {
            var token = await GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _http.PostAsync(
                $"{_config["Shiprocket:BaseUrl"]}/external/courier/assign/awb",
                new StringContent(JsonConvert.SerializeObject(new { shipment_id = shipmentId }), Encoding.UTF8, "application/json")
            );

            var json = await response.Content.ReadAsStringAsync();
            return JObject.Parse(json);
        }
    }
}
