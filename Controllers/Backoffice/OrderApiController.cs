using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsSite.Data;
using SportsSite.Entity;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace SportsSite.Controllers.Backoffice
{
    [PluginController("SportsSite")]
    public class OrderApiController : UmbracoAuthorizedApiController
    {
        private readonly AppDbContext _db;
        private readonly IMemberService _memberService;

        public OrderApiController(AppDbContext db, IMemberService memberService)
        {
            _db = db;
            _memberService = memberService;
        }

        // GET /umbraco/backoffice/SportsSite/OrderApi/GetOrders
        [HttpGet]
        public IActionResult GetOrders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? status = null,
            [FromQuery] string? paymentStatus = null,
            [FromQuery] string? search = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] string? sortOrder = "desc")
        {
            try
            {
                var query = _db.Orders
                    .Include(o => o.OrderItems)
                    .AsQueryable();

                // Filter by order status
                if (!string.IsNullOrWhiteSpace(status))
                {
                    query = query.Where(o => o.OrderStatus == status);
                }

                // Filter by payment status
                if (!string.IsNullOrWhiteSpace(paymentStatus))
                {
                    query = query.Where(o => o.PaymentStatus == paymentStatus);
                }

                // Search by order ID, member email, or tracking number
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var searchLower = search.ToLower();
                    query = query.Where(o =>
                        o.Id.ToString().Contains(searchLower) ||
                        o.TrackingNumber != null && o.TrackingNumber.ToLower().Contains(searchLower) ||
                        o.PayPalEmail != null && o.PayPalEmail.ToLower().Contains(searchLower));
                }

                // Sorting
                query = sortBy.ToLower() switch
                {
                    "totalamount" => sortOrder.ToLower() == "asc"
                        ? query.OrderBy(o => o.TotalAmount)
                        : query.OrderByDescending(o => o.TotalAmount),
                    "orderstatus" => sortOrder.ToLower() == "asc"
                        ? query.OrderBy(o => o.OrderStatus)
                        : query.OrderByDescending(o => o.OrderStatus),
                    _ => sortOrder.ToLower() == "asc"
                        ? query.OrderBy(o => o.CreatedAt)
                        : query.OrderByDescending(o => o.CreatedAt)
                };

                var totalCount = query.Count();
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                var orders = query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(o => new
                    {
                        o.Id,
                        o.MemberId,
                        MemberEmail = GetMemberEmail(o.MemberId),
                        o.CreatedAt,
                        o.TotalAmount,
                        o.OrderStatus,
                        o.PaymentStatus,
                        o.PaymentMethod,
                        o.ShippedAt,
                        o.TrackingNumber,
                        o.CourierName,
                        o.ShiprocketOrderId,
                        o.ShiprocketStatus,
                        o.PayPalOrderId,
                        o.PayPalStatus,
                        ItemCount = o.OrderItems.Count,
                        Items = o.OrderItems.Select(i => new
                        {
                            i.Id,
                            i.SKU,
                            i.Name,
                            i.Size,
                            i.Color,
                            i.Quantity,
                            i.Price
                        })
                    })
                    .ToList();

                return Ok(new
                {
                    Orders = orders,
                    Pagination = new
                    {
                        Page = page,
                        PageSize = pageSize,
                        TotalCount = totalCount,
                        TotalPages = totalPages
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to retrieve orders", message = ex.Message });
            }
        }

        // GET /umbraco/backoffice/SportsSite/OrderApi/GetOrder/{id}
        [HttpGet]
        public IActionResult GetOrder(int id)
        {
            try
            {
                var order = _db.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefault(o => o.Id == id);

                if (order == null)
                {
                    return NotFound(new { error = "Order not found" });
                }

                var shippingAddress = _db.Addresses.FirstOrDefault(a => a.Id == order.ShippingAddressId);
                var billingAddress = _db.Addresses.FirstOrDefault(a => a.Id == order.BillingAddressId);

                var result = new
                {
                    order.Id,
                    order.MemberId,
                    MemberEmail = GetMemberEmail(order.MemberId),
                    order.CreatedAt,
                    order.TotalAmount,
                    order.OrderStatus,
                    order.PaymentStatus,
                    order.PaymentMethod,
                    order.ShippedAt,
                    order.TrackingNumber,
                    order.CourierName,
                    ShippingAddress = shippingAddress != null ? new
                    {
                        shippingAddress.FullName,
                        shippingAddress.Address,
                        shippingAddress.Address2,
                        shippingAddress.City,
                        shippingAddress.State,
                        shippingAddress.Zip,
                        shippingAddress.Country,
                        shippingAddress.Phone,
                        shippingAddress.Email
                    } : null,
                    BillingAddress = billingAddress != null ? new
                    {
                        billingAddress.FullName,
                        billingAddress.Address,
                        billingAddress.Address2,
                        billingAddress.City,
                        billingAddress.State,
                        billingAddress.Zip,
                        billingAddress.Country,
                        billingAddress.Phone,
                        billingAddress.Email
                    } : null,
                    Shiprocket = new
                    {
                        order.ShiprocketOrderId,
                        order.ShiprocketStatus,
                        order.ShiprocketShipmentId
                    },
                    PayPal = new
                    {
                        order.PayPalOrderId,
                        order.PayPalCaptureId,
                        order.PayPalPayerId,
                        order.PayPalEmail,
                        order.PayPalStatus
                    },
                    Items = order.OrderItems.Select(i => new
                    {
                        i.Id,
                        i.SKU,
                        i.Name,
                        i.Size,
                        i.Color,
                        i.Quantity,
                        i.Price,
                        Subtotal = i.Quantity * i.Price
                    })
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to retrieve order", message = ex.Message });
            }
        }

        // PUT /umbraco/backoffice/SportsSite/OrderApi/UpdateOrderStatus/{id}
        [HttpPut]
        public IActionResult UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequest request)
        {
            try
            {
                var order = _db.Orders.FirstOrDefault(o => o.Id == id);
                if (order == null)
                {
                    return NotFound(new { error = "Order not found" });
                }

                order.OrderStatus = request.Status;
                
                if (request.Status == "Shipped" && !order.ShippedAt.HasValue)
                {
                    order.ShippedAt = DateTime.UtcNow;
                }

                if (!string.IsNullOrWhiteSpace(request.TrackingNumber))
                {
                    order.TrackingNumber = request.TrackingNumber;
                }

                if (!string.IsNullOrWhiteSpace(request.CourierName))
                {
                    order.CourierName = request.CourierName;
                }

                _db.SaveChanges();

                return Ok(new { message = "Order status updated successfully", orderId = id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to update order status", message = ex.Message });
            }
        }

        // PUT /umbraco/backoffice/SportsSite/OrderApi/UpdatePaymentStatus/{id}
        [HttpPut]
        public IActionResult UpdatePaymentStatus(int id, [FromBody] UpdatePaymentStatusRequest request)
        {
            try
            {
                var order = _db.Orders.FirstOrDefault(o => o.Id == id);
                if (order == null)
                {
                    return NotFound(new { error = "Order not found" });
                }

                order.PaymentStatus = request.PaymentStatus;
                _db.SaveChanges();

                return Ok(new { message = "Payment status updated successfully", orderId = id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to update payment status", message = ex.Message });
            }
        }

        // PUT /umbraco/backoffice/SportsSite/OrderApi/UpdateShippingInfo/{id}
        [HttpPut]
        public IActionResult UpdateShippingInfo(int id, [FromBody] UpdateShippingInfoRequest request)
        {
            try
            {
                var order = _db.Orders.FirstOrDefault(o => o.Id == id);
                if (order == null)
                {
                    return NotFound(new { error = "Order not found" });
                }

                if (!string.IsNullOrWhiteSpace(request.TrackingNumber))
                {
                    order.TrackingNumber = request.TrackingNumber;
                }

                if (!string.IsNullOrWhiteSpace(request.CourierName))
                {
                    order.CourierName = request.CourierName;
                }

                if (request.ShippedAt.HasValue)
                {
                    order.ShippedAt = request.ShippedAt;
                }

                if (!string.IsNullOrWhiteSpace(request.ShiprocketOrderId))
                {
                    order.ShiprocketOrderId = request.ShiprocketOrderId;
                }

                if (!string.IsNullOrWhiteSpace(request.ShiprocketStatus))
                {
                    order.ShiprocketStatus = request.ShiprocketStatus;
                }

                if (!string.IsNullOrWhiteSpace(request.ShiprocketShipmentId))
                {
                    order.ShiprocketShipmentId = request.ShiprocketShipmentId;
                }

                _db.SaveChanges();

                return Ok(new { message = "Shipping information updated successfully", orderId = id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to update shipping information", message = ex.Message });
            }
        }

        // GET /umbraco/backoffice/SportsSite/OrderApi/GetOrderStats
        [HttpGet]
        public IActionResult GetOrderStats()
        {
            try
            {
                var totalOrders = _db.Orders.Count();
                var totalRevenue = _db.Orders.Sum(o => o.TotalAmount);
                var ordersByStatus = _db.Orders
                    .GroupBy(o => o.OrderStatus)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToList();
                var ordersByPaymentStatus = _db.Orders
                    .GroupBy(o => o.PaymentStatus ?? "Unknown")
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToList();

                return Ok(new
                {
                    TotalOrders = totalOrders,
                    TotalRevenue = totalRevenue,
                    OrdersByStatus = ordersByStatus,
                    OrdersByPaymentStatus = ordersByPaymentStatus
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to retrieve order statistics", message = ex.Message });
            }
        }

        private string? GetMemberEmail(int memberId)
        {
            try
            {
                // Umbraco members use Guid IDs, but we store them as int (Convert.ToInt32)
                // So we need to iterate through members to find the matching one
                var allMembers = _memberService.GetAllMembers();
                foreach (var member in allMembers)
                {
                    if (Convert.ToInt32(member.Id) == memberId)
                    {
                        return member.Email;
                    }
                }
                return null;
            }
            catch
            {
                return null;
            }
        }
    }

    // Request DTOs
    public class UpdateOrderStatusRequest
    {
        public string Status { get; set; } = string.Empty;
        public string? TrackingNumber { get; set; }
        public string? CourierName { get; set; }
    }

    public class UpdatePaymentStatusRequest
    {
        public string PaymentStatus { get; set; } = string.Empty;
    }

    public class UpdateShippingInfoRequest
    {
        public string? TrackingNumber { get; set; }
        public string? CourierName { get; set; }
        public DateTime? ShippedAt { get; set; }
        public string? ShiprocketOrderId { get; set; }
        public string? ShiprocketStatus { get; set; }
        public string? ShiprocketShipmentId { get; set; }
    }
}

