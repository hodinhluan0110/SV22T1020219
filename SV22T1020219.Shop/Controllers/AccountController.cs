using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using SV22T1020219.BusinessLayers;
using SV22T1020219.DataLayers.SQLServer;
using SV22T1020219.Models.Common;
using SV22T1020219.Models.Partner;
using SV22T1020219.Models.Security;
using SV22T1020219.Shop.Models;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace SV22T1020219.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly string connectionString = Configuration.ConnectionString;
        private const string SHOPPING_CART = "ShoppingCart";

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            // Giữ lại tên đăng nhập để fill lại vào form nếu có lỗi
            ViewBag.Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập Email và Mật khẩu");
                return View();
            }

            // 1. Kiểm tra trạng thái tài khoản (IsLocked)
            var customerRepo = new CustomerRepository(connectionString);
            var customerPaged = await customerRepo.ListAsync(new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            var customer = customerPaged.DataItems?.FirstOrDefault(c => c.Email.Equals(username, StringComparison.OrdinalIgnoreCase));

            if (customer != null && customer.IsLocked)
            {
                ModelState.AddModelError("Error", "Tài khoản hiện đang bị khoá vui lòng liên hệ CSKH để biết thêm chi tiết.");
                return View();
            }

            // 2. Kiểm tra thông tin đăng nhập
            string hashedPassword = CryptHelper.HashMD5(password);
            var accountRepo = new CustomerAccountRepository(connectionString);
            var userAccount = await accountRepo.AuthorizeAsync(username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tài khoản hoặc mật khẩu không chính xác.");
                return View();
            }

            // 3. Đăng nhập thành công - Tạo Claims thủ công
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, userAccount.UserName),
                new Claim(ClaimTypes.GivenName, userAccount.DisplayName),
                new Claim(ClaimTypes.Email, userAccount.Email),
                new Claim(ClaimTypes.Role, "Customer"),
                new Claim("UserId", userAccount.UserId ?? "")
            };

            var identity = new ClaimsIdentity(claims, "CustomerCookie");
            var principal = new ClaimsPrincipal(identity);

            // Ghi nhận phiên đăng nhập vào Cookie
            await HttpContext.SignInAsync("CustomerCookie", principal);

            // 4. LOGIC GỘP GIỎ HÀNG (Session + Cookie)
            var sessionCart = HttpContext.Session.Get<List<CartItem>>(SHOPPING_CART) ?? new List<CartItem>();
            string safeUserName = userAccount.UserName.Replace("@", "_").Replace(".", "_");
            string cookieName = $"SavedCart_{safeUserName}";

            string savedCartJson = Request.Cookies[cookieName];
            var savedCart = string.IsNullOrEmpty(savedCartJson)
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(savedCartJson) ?? new List<CartItem>();

            foreach (var item in sessionCart)
            {
                var existItem = savedCart.FirstOrDefault(x => x.ProductID == item.ProductID);
                if (existItem != null)
                {
                    existItem.Quantity += item.Quantity;
                }
                else
                {
                    savedCart.Add(item);
                }
            }

            HttpContext.Session.Set(SHOPPING_CART, savedCart);
            CookieOptions cookieOptions = new CookieOptions { Expires = DateTime.Now.AddDays(30) };
            Response.Cookies.Append(cookieName, JsonConvert.SerializeObject(savedCart), cookieOptions);

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CustomerCookie");
            HttpContext.Session.Remove(SHOPPING_CART);
            return RedirectToAction("Login");
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Register()
        {
            var provinceRepo = new ProvinceRepository(connectionString);
            ViewBag.Provinces = await provinceRepo.ListAsync();
            return View(new Customer());
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(Customer data, string password, string confirmPassword)
        {
            // Kiểm tra mật khẩu
            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                ModelState.AddModelError("Error", "Mật khẩu phải có ít nhất 6 ký tự.");
            }
            else if (password != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không khớp.");
            }

            // Kiểm tra định dạng Email (Có dấu @ và kết thúc bằng .com)
            string emailToCheck = data?.Email ?? "";
            string emailPattern = @"^[^@\s]+@[^@\s]+\.com$";

            if (string.IsNullOrWhiteSpace(emailToCheck) || !Regex.IsMatch(emailToCheck, emailPattern, RegexOptions.IgnoreCase))
            {
                ModelState.AddModelError("Error", "Email không hợp lệ (Phải có dấu @ và kết thúc bằng .com)");
            }

            // Kiểm tra Email đã tồn tại chưa
            var customerRepo = new CustomerRepository(connectionString);
            if (ModelState.IsValid && !await customerRepo.ValidateEmailAsync(emailToCheck))
            {
                ModelState.AddModelError("Error", "Email này đã được đăng ký cho một tài khoản khác.");
            }

            if (ModelState.IsValid)
            {
                data.ContactName = data.CustomerName;
                data.IsLocked = false;

                int customerId = await customerRepo.AddAsync(data);
                if (customerId > 0)
                {
                    var accountRepo = new CustomerAccountRepository(connectionString);
                    _ = await accountRepo.ChangePasswordAsync(data.Email, CryptHelper.HashMD5(password));

                    TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                    return RedirectToAction("Login");
                }
            }

            // Nếu có lỗi, load lại danh sách tỉnh thành
            var provinceRepo = new ProvinceRepository(connectionString);
            ViewBag.Provinces = await provinceRepo.ListAsync();
            return View(data);
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            string email = User.Identity?.Name ?? "";
            var customerRepo = new CustomerRepository(connectionString);

            var customerPaged = await customerRepo.ListAsync(new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            var customer = customerPaged.DataItems?.FirstOrDefault(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

            if (customer == null) return RedirectToAction("Login");

            var provinceRepo = new ProvinceRepository(connectionString);
            ViewBag.Provinces = await provinceRepo.ListAsync();

            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(Customer data)
        {
            string email = User.Identity?.Name ?? "";
            var customerRepo = new CustomerRepository(connectionString);

            var customerPaged = await customerRepo.ListAsync(new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" });
            var currentCustomer = customerPaged.DataItems?.FirstOrDefault(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

            if (currentCustomer == null) return RedirectToAction("Login");

            currentCustomer.CustomerName = data.CustomerName ?? currentCustomer.CustomerName;
            currentCustomer.Phone = data.Phone ?? "";
            currentCustomer.Address = data.Address ?? "";
            currentCustomer.Province = data.Province ?? "";

            bool result = await customerRepo.UpdateAsync(currentCustomer);
            if (result)
                TempData["ProfileSuccess"] = "Cập nhật thông tin cá nhân thành công!";
            else
                TempData["ProfileError"] = "Có lỗi xảy ra, không thể cập nhật thông tin.";

            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                TempData["PasswordError"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                return RedirectToAction("Profile");
            }
            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "Mật khẩu xác nhận không khớp.";
                return RedirectToAction("Profile");
            }

            string email = User.Identity?.Name ?? "";
            var accountRepo = new CustomerAccountRepository(connectionString);

            var userAccount = await accountRepo.AuthorizeAsync(email, CryptHelper.HashMD5(oldPassword));
            if (userAccount == null)
            {
                TempData["PasswordError"] = "Mật khẩu hiện tại không chính xác.";
                return RedirectToAction("Profile");
            }

            bool result = await accountRepo.ChangePasswordAsync(email, CryptHelper.HashMD5(newPassword));
            if (result)
            {
                TempData["Success"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                return RedirectToAction("Logout");
            }

            TempData["PasswordError"] = "Lỗi hệ thống, không thể đổi mật khẩu lúc này.";
            return RedirectToAction("Profile");
        }
    }
}