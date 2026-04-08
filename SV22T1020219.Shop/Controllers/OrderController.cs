using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020219.BusinessLayers;
using SV22T1020219.Models.Common;
using SV22T1020219.Models.Sales;
using SV22T1020219.Shop.AppCodes; // Bổ sung namespace chứa ShoppingCartHelper
using System.Security.Claims;

namespace SV22T1020219.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private async Task<SV22T1020219.Models.Partner.Customer?> GetCurrentCustomerAsync()
        {
            string email = User.Identity?.Name ?? "";

            // Lấy thông tin khách hàng qua BLL
            var customerPaged = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            return customerPaged?.DataItems?.FirstOrDefault(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            // ĐỔI: Đọc trực tiếp từ Session giống CartController
            var cart = HttpContext.Session.Get<List<SV22T1020219.Shop.Models.CartItem>>("ShoppingCart");
            if (cart == null || !cart.Any())
                return RedirectToAction("Index", "Cart");

            var customer = await GetCurrentCustomerAsync();
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> PlaceOrder(string deliveryName, string deliveryPhone, string deliveryProvince, string deliveryAddress)
        {
            // ĐỔI: Đọc trực tiếp từ Session
            var cart = HttpContext.Session.Get<List<SV22T1020219.Shop.Models.CartItem>>("ShoppingCart");
            if (cart == null || !cart.Any())
                return RedirectToAction("Index", "Home");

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
                await PartnerDataService.UpdateCustomerAsync(customer);
            }

            string fullDeliveryAddress = $"Người nhận: {deliveryName.Trim()} | SĐT: {deliveryPhone.Trim()} | Đ/C: {deliveryAddress.Trim()}";

            try
            {
                int orderId = await SalesDataService.AddOrderAsync(customer.CustomerID, deliveryProvince.Trim(), fullDeliveryAddress);

                if (orderId > 0)
                {
                    // Đã đồng bộ kiểu CartItem, lưu trực tiếp các thuộc tính
                    foreach (var item in cart)
                    {
                        await SalesDataService.AddDetailAsync(new OrderDetail
                        {
                            OrderID = orderId,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            SalePrice = item.SalePrice
                        });
                    }

                    // ĐỔI: Xóa giỏ hàng trong Session bằng lệnh Remove
                    HttpContext.Session.Remove("ShoppingCart");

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

            var searchInput = new OrderSearchInput
            {
                Page = 1,
                PageSize = 0,
                SearchValue = customer.CustomerName,
                Status = 0
            };

            var allOrders = await SalesDataService.ListOrdersAsync(searchInput);

            var myOrders = allOrders?.DataItems?
                                   .Where(o => o.CustomerID == customer.CustomerID)
                                   .OrderByDescending(o => o.OrderTime)
                                   .ToList() ?? new List<OrderViewInfo>();

            return View(myOrders);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("History");

            var customer = await GetCurrentCustomerAsync();
            if (order.CustomerEmail != customer?.Email)
                return RedirectToAction("History");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Details = details;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("History");

            var customer = await GetCurrentCustomerAsync();
            if (order.CustomerEmail != customer?.Email)
                return RedirectToAction("History");

            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
            {
                TempData["Message"] = "Đơn hàng đã được bàn giao vận chuyển, không thể tự hủy.";
                return RedirectToAction("Detail", new { id = id });
            }

            bool result = await SalesDataService.CancelOrderAsync(id);

            if (result)
                TempData["Message"] = "Đơn hàng của bạn đã được hủy thành công.";
            else
                TempData["Message"] = "Có lỗi xảy ra, không thể hủy đơn hàng.";

            return RedirectToAction("Detail", new { id = id });
        }
    }
}