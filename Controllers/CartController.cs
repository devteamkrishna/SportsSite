using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SportsSite.Data;
using SportsSite.Models;
using SportsSite.Entity;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Web.Common.UmbracoContext;
using Umbraco.Extensions;
using static SportsSite.Models.Checkout;
using System.Web;
using Microsoft.AspNetCore.SignalR;
using SportsSite.IServices;
using Umbraco.Cms.Web.Common.Security;
using OfficeOpenXml.FormulaParsing.Excel.Functions.RefAndLookup;
using System.Net.Http.Headers;
using System.Text;
using SportsSite.Services;


namespace SportsSite.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly AppDbContext _context;
        private readonly IUmbracoContextAccessor _umbracoContextAccessor;
        private readonly IUmbracoHelperAccessor _umbracoHelperAccessor;
        private UmbracoHelper _umbracoHelper;
        private readonly IMemberManager _memberManager;
        private readonly IConfiguration _configuration;
        private readonly IShiprocketService _shiprocketService;
        public CartController(ICartService cartService, IMemberManager memberManager, AppDbContext context, IUmbracoContextAccessor umbracoContextAccessor, IUmbracoHelperAccessor umbracoHelperAccessor, IConfiguration configuration, IShiprocketService shiprocketService)
        {
            _cartService = cartService;
            _context = context;
            _memberManager = memberManager;
            _umbracoContextAccessor = umbracoContextAccessor;
            _umbracoHelperAccessor = umbracoHelperAccessor;
            if (_umbracoHelperAccessor.TryGetUmbracoHelper(out var helper))
            {
                _umbracoHelper = helper;
            }
            _configuration = configuration;
            _shiprocketService = shiprocketService;
        }

        #region Cart Actions

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string sku, string name, decimal price, string size, string color, int quantity)
        {
            if (quantity < 1 || string.IsNullOrWhiteSpace(size) || string.IsNullOrWhiteSpace(color))
            {
                TempData["Error"] = "Please select a valid quantity, size, and color.";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var item = new CartItem
            {
                SKU = sku,
                Name = name,
                Price = price,
                Size = size,
                Color = color,
                Quantity = quantity
            };

            await _cartService.AddItemAsync(item);

            TempData["Success"] = "Item added to cart!";
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(string name, int quantity)
        {
            await _cartService.UpdateItemAsync(name, quantity);
            return Redirect("/cart");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(string name)
        {
            await _cartService.RemoveItemAsync(name);
            return Redirect("/cart");
        }

        [HttpGet]
        public IActionResult Shipping()
        {
            //var model = new Addresses();
            //return View("Shipping", model);

            Addresses shippingAddress = null;

            if (_memberManager.IsLoggedIn())
            {
                var member = GetCurrentMemberDbIdAsync();
                if (member != null)
                {
                    shippingAddress = _context.Addresses
                        .Where(a => a.MemberId == member.Id && a.Type == "Shipping")
                        .OrderByDescending(a => a.Id)
                        .FirstOrDefault();
                }
            }

            return View("Shipping", shippingAddress ?? new Addresses());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveShipping(Addresses model)
        {
            var memberId = await GetCurrentMemberDbIdAsync();
            if (memberId == 0)
            {
                TempData["ReturnUrl"] = "/checkout/shipping";
                return Redirect("/Account/Login");
            }

            // 🔍 Check if the same address already exists
            var existingAddress = await _context.Addresses.FirstOrDefaultAsync(a =>
                a.MemberId == memberId &&
                a.Type == "Shipping" &&
                a.FullName == model.FullName &&
                a.LastName == model.LastName &&
                a.Address == model.Address &&
                a.Address2 == model.Address2 &&
                a.City == model.City &&
                a.State == model.State &&
                a.Zip == model.Zip &&
                a.Country == model.Country &&
                a.Email == model.Email &&
                a.Phone == model.Phone
            );
            Addresses address = null;
            if (existingAddress == null)
            {
                address = new Addresses
                {
                    MemberId = memberId,
                    Type = "Shipping",
                    Label = model.Label ?? "Checkout",
                    FullName = model.FullName,
                    LastName = model.LastName,
                    Address = model.Address,
                    Address2 = model.Address2,
                    City = model.City,
                    State = model.State,
                    Zip = model.Zip,
                    Country = string.IsNullOrEmpty(model.Country) ? "India" : model.Country,
                    Email = model.Email,
                    Phone = model.Phone,
                    IsDefault = model.IsDefault,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                _context.Addresses.Add(address);
                await _context.SaveChangesAsync();
            }
            return Redirect("/checkout/billing");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBilling(Addresses model)
        {
            var memberId = await GetCurrentMemberDbIdAsync();

            // Check if a matching billing address already exists for this user
            var existing = await _context.Addresses
                .FirstOrDefaultAsync(a =>
                    a.MemberId == memberId &&
                    a.Type == "Billing" &&
                    a.FullName == model.FullName &&
                    a.LastName == model.LastName &&
                    a.Address == model.Address &&
                    a.Address2 == model.Address2 &&
                    a.City == model.City &&
                    a.State == model.State &&
                    a.Zip == model.Zip &&
                    a.Country == model.Country &&
                    a.Email == model.Email &&
                    a.Phone == model.Phone
                );

            Addresses address = null;

            if (existing == null)
            {
                address = new Addresses
                {
                    MemberId = memberId,
                    Type = "Billing",
                    Label = model.Label ?? "Checkout",
                    FullName = model.FullName,
                    LastName = model.LastName,
                    Address = model.Address,
                    Address2 = model.Address2,
                    City = model.City,
                    State = model.State,
                    Zip = model.Zip,
                    Country = string.IsNullOrEmpty(model.Country) ? "India" : model.Country,
                    Email = model.Email,
                    Phone = model.Phone,
                    IsDefault = model.IsDefault,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                _context.Addresses.Add(address);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("OrderSummary");
        }

        [HttpGet]
        [Route("checkout/ordersummary")]
        public IActionResult OrderSummary()
        {
            if (_umbracoHelper == null)
            {
                return StatusCode(500, "UmbracoHelper not available.");
            }

            var contentNode = _umbracoHelper.ContentAtRoot().SelectMany(x => x.DescendantsOrSelf()).FirstOrDefault(x => x.ContentType.Alias == "orderSummary");

            if (contentNode == null)
                return NotFound("OrderSummary page not found.");

            return View("OrderSummary", contentNode);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OrderSummaryConfirmed(string paymentMethod, string paymentStatus, string payPalOrderId, string payPalCaptureId, string payPalPayerId, string payPalPayerEmail)
        {
            try
            {
                var memberId = await GetCurrentMemberDbIdAsync();

                var shipping = await _context.Addresses
                    .Where(a => a.MemberId == memberId && a.Type == "Shipping")
                    .OrderByDescending(a => a.IsDefault)
                    .FirstOrDefaultAsync();

                var billing = await _context.Addresses
                    .Where(a => a.MemberId == memberId && a.Type == "Billing")
                    .OrderByDescending(a => a.IsDefault)
                    .FirstOrDefaultAsync();

                var cartJson = await _cartService.GetCartJsonAsync();
                var cartItems = string.IsNullOrWhiteSpace(cartJson)
                    ? new List<CartItem>()
                    : JsonConvert.DeserializeObject<List<CartItem>>(cartJson);

                // ✅ Create new order
                var order = new Order
                {
                    ShippingAddressId = shipping.Id,
                    BillingAddressId = billing.Id,
                    CreatedAt = DateTime.UtcNow,
                    PaymentMethod = paymentMethod,
                    TotalAmount = cartItems.Sum(i => i.Price * i.Quantity),
                };

                // ✅ Handle PayPal-specific details
                if (paymentMethod == "PayPal")
                {
                    order.PayPalOrderId = payPalOrderId;
                    order.PayPalCaptureId = payPalCaptureId;
                    order.PayPalPayerId = payPalPayerId;
                    order.PayPalEmail = payPalPayerEmail;
                    order.PayPalStatus = paymentStatus;

                    // Set human-readable payment status
                    if (paymentStatus == "COMPLETED" || paymentStatus == "CAPTURED")
                        order.PaymentStatus = "Paid";
                    else if (paymentStatus == "CANCELLED" || paymentStatus == "VOIDED")
                        order.PaymentStatus = "Cancelled";
                    else
                        order.PaymentStatus = "Pending";
                }
                else
                {
                    // COD fallback
                    order.PaymentStatus = "Pending";
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // ✅ Save all order items
                var orderItems = cartItems.Select(item => new OrderItem
                {
                    OrderId = order.Id,
                    SKU = item.SKU,
                    Name = item.Name,
                    Size = item.Size,
                    Color = item.Color,
                    Quantity = item.Quantity,
                    Price = item.Price
                }).ToList();

                _context.OrderItems.AddRange(orderItems);
                await _context.SaveChangesAsync();


                if (order.PaymentStatus == "Paid")
                {
                    var orderItemEntities = await _context.OrderItems
                        .Where(i => i.OrderId == order.Id)
                        .ToListAsync();

                    // 1️⃣ Create Shiprocket shipment
                    var shiprocketResponse = await _shiprocketService.CreateShipmentAsync(order, shipping, orderItemEntities);

                    if (shiprocketResponse?["shipment_id"] != null)
                    {
                        order.ShiprocketOrderId = shiprocketResponse["order_id"]?.ToString();
                        order.ShiprocketShipmentId = shiprocketResponse["shipment_id"]?.ToString();
                        order.ShiprocketStatus = shiprocketResponse["status"]?.ToString();

                        // 2️⃣ Generate AWB (Assign Courier)
                        var shipmentId = shiprocketResponse["shipment_id"]?.ToString();
                        if (!string.IsNullOrEmpty(shipmentId))
                        {
                            var awbResponse = await _shiprocketService.AssignAwbAsync(shipmentId);

                            var awbData = awbResponse?["response"]?["data"];
                            if (awbData != null)
                            {
                                order.TrackingNumber = awbData["awb_code"]?.ToString();
                                //order.c = awbData["courier_company_id"]?.ToString();
                                order.ShiprocketShipmentId = awbData["shipment_id"]?.ToString();
                                order.CourierName = awbData["courier_name"]?.ToString();
                                order.OrderStatus = "Shipped";
                                order.ShippedAt = DateTime.UtcNow;
                                order.ShiprocketStatus = "AWB Assigned";
                            }
                        }

                        await _context.SaveChangesAsync();
                    }
                }
                // For COD orders, skip ShipEngine API call for now (as per requirements)

                var member = await _memberManager.GetCurrentMemberAsync();
                if (memberId > 0 && order.PaymentStatus == "Paid")
                {
                    var memberCart = _context.MemberCart.Where(c => c.MemberId == member.Key);
                    _context.MemberCart.RemoveRange(memberCart);
                    await _context.SaveChangesAsync();
                }

                if (order.PaymentStatus == "Paid")
                {
                    return View("Confirmation", order);
                }
                else if (order.PaymentStatus == "Cancelled")
                {
                    // Show cancelled page
                    return View("OrderCancelled", order);
                }
                return View("OrderCancelled", order);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<int> GetCurrentMemberDbIdAsync()
        {
            var member = await _memberManager.GetCurrentMemberAsync();
            return member != null ? Convert.ToInt32(member.Id) : 0;
        }
        #endregion

        #region Cart Helpers (keep method names)
        private Task<List<CartItem>> GetCartAsync() => _cartService.GetCartAsync();
        private Task SaveCartAsync(List<CartItem> cart) => _cartService.SaveCartAsync(cart);
        public Task<List<CartItem>> GetMemberCart(Guid memberId) => _cartService.GetMemberCart(memberId);
        public Task SaveMemberCart(Guid memberId, List<CartItem> cart) => _cartService.SaveMemberCart(memberId, cart);
        public List<CartItem> GetGuestCart() => _cartService.GetGuestCart();
        public void SaveGuestCart(List<CartItem> cart) => _cartService.SaveGuestCart(cart);
        #endregion

    }
}
