using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020219.Admin;
using SV22T1020219.BusinessLayers;
using SV22T1020219.Models.HR;
using SV22T1020219.Models.Security;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020219.Admin.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đủ tên đăng nhập và mật khẩu");
                return View();
            }

            // Mã hóa MD5
            string hashedPassword = CryptHelper.HashMD5(password);

            // 1. GỌI SERVICE: Trả về đối tượng UserAccount
            var userAccount = await SecurityDataService.EmployeeAuthorizeAsync(username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không đúng!");
                return View();
            }
            if (userAccount.IsWorking == false)
            {
                ModelState.AddModelError("Error", "Tài khoản không khả dụng!");
                return View();
            }

            // 2. CHUYỂN ĐỔI SANG WEBUSERDATA: 
            // Fix lỗi "Possible null reference" bằng cách dùng ?? ""
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId ?? "",
                UserName = userAccount.UserName ?? "",
                DisplayName = userAccount.DisplayName ?? "",
                Email = userAccount.Email ?? "",
                Photo = userAccount.Photo ?? "",
                // Fix lỗi RoleNames: Tách chuỗi vai trò
                Roles = (userAccount.RoleNames ?? "").Split(',').ToList()
            };

            // 3. ĐĂNG NHẬP (Lưu Cookie)
            await HttpContext.SignInAsync
            (
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal()
            );

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin!");
                return View();
            }
            if (oldPassword == newPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu mới không được trùng với mật khẩu hiện tại!");
                return View();
            }
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không khớp!");
                return View();
            }

            // Fix lỗi GetUserData(): Đảm bảo bạn đã using SV22T1020219.Admin
            string userName = User.GetUserData()?.UserName ?? "";

            string hashedOldPassword = CryptHelper.HashMD5(oldPassword);
            string hashedNewPassword = CryptHelper.HashMD5(newPassword);

            bool result = SecurityDataService.ChangePassword(userName, hashedOldPassword, hashedNewPassword);

            if (!result)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không chính xác!");
                return View();
            }

            ViewBag.Message = "Đổi mật khẩu thành công!";
            return View();
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}