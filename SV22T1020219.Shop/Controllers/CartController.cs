using Microsoft.AspNetCore.Mvc;
using SV22T1020219.BusinessLayers;
using SV22T1020219.Shop.Models;
using SV22T1020219.Models.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json; // Cần thiết để lưu Cookie
using Microsoft.AspNetCore.Http; // Cần thiết cho CookieOptions
using System;

namespace SV22T1020219.Shop.Controllers
{
    public class CartController : Controller
    {
        private const string SHOPPING_CART = "ShoppingCart";

        // Hàm hỗ trợ lấy giỏ hàng từ Session
        private List<CartItem> GetCart()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(SHOPPING_CART);
            return cart ?? new List<CartItem>();
        }

        // ==========================================
        // HÀM ĐỒNG BỘ SESSION & COOKIE
        // ==========================================
        private void SaveCartSession(List<CartItem> cart)
        {
            // 1. Luôn lưu vào Session
            HttpContext.Session.Set(SHOPPING_CART, cart);

            // 2. Nếu khách đã đăng nhập, lưu backup giỏ hàng vào Cookie riêng của họ
            if (User.Identity != null && User.Identity.IsAuthenticated && !string.IsNullOrEmpty(User.Identity.Name))
            {
                // THÊM DÒNG NÀY ĐỂ LÀM SẠCH TÊN COOKIE:
                string safeUserName = User.Identity.Name.Replace("@", "_").Replace(".", "_");
                string cookieName = $"SavedCart_{safeUserName}";

                CookieOptions options = new CookieOptions { Expires = DateTime.Now.AddDays(30) };
                Response.Cookies.Append(cookieName, JsonConvert.SerializeObject(cart), options);
            }
        }

        // 1. Hiển thị trang Giỏ hàng
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // 2. API thêm vào giỏ (Dùng AJAX từ trang chủ/chi tiết)
        public async Task<IActionResult> AddToCartApi(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);

            if (item != null)
            {
                item.Quantity++;
            }
            else
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product != null)
                {
                    cart.Add(new CartItem
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName,
                        Photo = product.Photo ?? "",
                        SalePrice = product.Price,
                        Quantity = 1
                    });
                }
            }

            // Gọi hàm đồng bộ thay vì lưu Session thông thường
            SaveCartSession(cart);
            return Json(new { success = true, count = cart.Sum(s => s.Quantity) });
        }

        // 3. Tăng số lượng (+)
        public IActionResult Increase(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                item.Quantity++;
                SaveCartSession(cart);
            }
            return RedirectToAction("Index");
        }

        // 4. Giảm số lượng (-)
        public IActionResult Decrease(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                item.Quantity--;
                if (item.Quantity <= 0) cart.Remove(item);

                SaveCartSession(cart);
            }
            return RedirectToAction("Index");
        }

        // 5. Xóa sản phẩm
        public IActionResult Remove(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                cart.Remove(item);
                SaveCartSession(cart);
                TempData["DeleteSuccess"] = "Đã xóa sản phẩm khỏi giỏ hàng!";
            }
            return RedirectToAction("Index");
        }

        // 6. Làm trống giỏ hàng
        public IActionResult Clear()
        {
            var cart = new List<CartItem>(); // Khởi tạo giỏ rỗng
            SaveCartSession(cart);           // Lưu giỏ rỗng đè lên Session và Cookie
            return RedirectToAction("Index");
        }
    }
}