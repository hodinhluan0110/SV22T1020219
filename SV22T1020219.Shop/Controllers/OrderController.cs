using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020219.BusinessLayers;
using SV22T1020219.DataLayers.SQLServer;
using SV22T1020219.Models.Common;
using SV22T1020219.Models.Sales;
using SV22T1020219.Shop.Models;
using System.Security.Claims;

namespace SV22T1020219.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string SHOPPING_CART = "ShoppingCart";
        private readonly string connectionString = Configuration.ConnectionString;

        private async Task<SV22T1020219.Models.Partner.Customer?> GetCurrentCustomerAsync()
        {
            string email = User.Identity?.Name ?? "";
            var customerRepo = new CustomerRepository(connectionString);
            var customerPaged = await customerRepo.ListAsync(new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            return customerPaged?.DataItems?.FirstOrDefault(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(SHOPPING_CART);
            if (cart == null || !cart.Any()) return RedirectToAction("Index", "Cart");

            var customer = await GetCurrentCustomerAsync();
            var provinceRepo = new ProvinceRepository(connectionString);
            ViewBag.Provinces = await provinceRepo.ListAsync();

            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> PlaceOrder(string deliveryName, string deliveryPhone, string deliveryProvince, string deliveryAddress)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(SHOPPING_CART);
            if (cart == null || !cart.Any()) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress) || string.IsNullOrWhiteSpace(deliveryName) || string.IsNullOrWhiteSpace(deliveryPhone))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ thông tin giao hàng và Số điện thoại.";
                return RedirectToAction("Checkout");
            }

            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
            {
                TempData["Error"] = "Lỗi xác thực thông tin khách hàng.";
                return RedirectToAction("Checkout");
            }

            if (customer.ContactName != deliveryName.Trim())
            {
                customer.ContactName = deliveryName.Trim();
                var customerRepo = new CustomerRepository(connectionString);
                await customerRepo.UpdateAsync(customer);
            }

            string fullDeliveryAddress = $"Người nhận: {deliveryName.Trim()} | SĐT: {deliveryPhone.Trim()} | Đ/C: {deliveryAddress.Trim()}";

            var order = new Order
            {
                CustomerID = customer.CustomerID,
                OrderTime = DateTime.Now,
                DeliveryProvince = deliveryProvince.Trim(),
                DeliveryAddress = fullDeliveryAddress,
                Status = OrderStatusEnum.New
            };

            var orderRepo = new OrderRepository(connectionString);
            try
            {
                int orderId = await orderRepo.AddAsync(order);
                if (orderId > 0)
                {
                    foreach (var item in cart)
                    {
                        await orderRepo.AddDetailAsync(new OrderDetail
                        {
                            OrderID = orderId,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            SalePrice = item.SalePrice
                        });
                    }
                    HttpContext.Session.Remove(SHOPPING_CART);
                    string safeUserName = customer.Email.Replace("@", "_").Replace(".", "_");
                    Response.Cookies.Delete($"SavedCart_{safeUserName}");
                    return RedirectToAction("Success", new { id = orderId });
                }
                else
                {
                    TempData["Error"] = "Không thể khởi tạo đơn hàng. Vui lòng thử lại.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi hệ thống khi lưu đơn hàng: " + ex.Message;
            }
            return RedirectToAction("Checkout");
        }

        public IActionResult Success(int id)
        {
            ViewBag.OrderID = id;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null) return RedirectToAction("Login", "Account");

            var orderRepo = new OrderRepository(connectionString);
            var searchInput = new OrderSearchInput
            {
                Page = 1,
                PageSize = 0,
                SearchValue = customer.CustomerName,
                Status = 0
            };

            var allOrders = await orderRepo.ListAsync(searchInput);

            // Xử lý an toàn cho DataItems (Fix lỗi Possible null reference)
            var myOrders = allOrders?.DataItems?
                                   .Where(o => o.CustomerID == customer.CustomerID)
                                   .OrderByDescending(o => o.OrderTime)
                                   .ToList() ?? new List<OrderViewInfo>();

            return View(myOrders);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var orderRepo = new OrderRepository(connectionString);
            var order = await orderRepo.GetAsync(id);
            if (order == null) return RedirectToAction("History");

            var customer = await GetCurrentCustomerAsync();
            if (order.CustomerEmail != customer?.Email)
                return RedirectToAction("History");

            var details = await orderRepo.ListDetailsAsync(id);
            ViewBag.Details = details;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var orderRepo = new OrderRepository(connectionString);
            var order = await orderRepo.GetAsync(id);

            if (order == null) return RedirectToAction("History");

            var customer = await GetCurrentCustomerAsync();
            if (order.CustomerEmail != customer?.Email)
                return RedirectToAction("History");

            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
            {
                TempData["Message"] = "Đơn hàng đã được bàn giao vận chuyển, không thể tự hủy.";
                return RedirectToAction("Detail", new { id = id });
            }

            // FIX LỖI: Truyền đủ 5 tham số cho hàm UpdateStatusAsync của Library
            bool result = await orderRepo.UpdateStatusAsync(id, OrderStatusEnum.Cancelled, null, null, null);

            if (result)
                TempData["Message"] = "Đơn hàng của bạn đã được hủy thành công.";
            else
                TempData["Message"] = "Có lỗi xảy ra, không thể hủy đơn hàng.";

            return RedirectToAction("Detail", new { id = id });
        }
    }
}