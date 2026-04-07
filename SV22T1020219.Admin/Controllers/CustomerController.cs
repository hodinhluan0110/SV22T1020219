using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SV22T1020219.Admin;
using SV22T1020219.BusinessLayers;
using SV22T1020219.Models.Common;
using SV22T1020219.Models.Partner;

namespace SV22T1020219.Admin.Controllers
{
    [Authorize(Roles = "customer,admin")]
    public class CustomerController : Controller
    {
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CUSTOMER_SEARCH);
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            return View(input);
        }

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewData["Title"] = "Bổ sung khách hàng";
            var model = new Customer()
            {
                CustomerID = 0
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Cập nhật khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data)
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bổ sung khách hàng" : "Cập nhật thông tin khách hàng";

                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên khách hàng");
                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
                else if (!(await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID)))
                    ModelState.AddModelError(nameof(data.Email), "Email này bị trùng");
                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }

                if (string.IsNullOrEmpty(data.ContactName)) data.ContactName = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";

                if (data.CustomerID == 0)
                {
                    await PartnerDataService.AddCustomerAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ModelState.AddModelError("Error", "Hệ thống đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            ViewBag.CanDelete = !(await PartnerDataService.IsUsedCustomerAsync(id));

            return View(model);
        }

        // ======================== XỬ LÝ ĐỔI MẬT KHẨU ========================

        /// <summary>
        /// Xử lý cập nhật mật khẩu khách hàng (POST)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            // Lấy thông tin khách hàng để hiển thị (ví dụ: tên, email, id)
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> ChangePassword(int customerId, string newPassword, string confirmPassword)
        {
            // 1. Kiểm tra tính hợp lệ
            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");
            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không trùng khớp");

            if (!ModelState.IsValid)
            {
                // Nếu có lỗi, load lại thông tin khách hàng và trả về View hiển thị lỗi
                var model = await PartnerDataService.GetCustomerAsync(customerId);
                return View(model);
            }

            try
            {
                // 2. Lấy thông tin khách hàng hiện tại từ CSDL
                var customer = await PartnerDataService.GetCustomerAsync(customerId);
                if (customer == null)
                    return RedirectToAction("Index");

                // 3. Mã hóa mật khẩu mới bằng CryptHelper
                string hashedPassword = CryptHelper.HashMD5(newPassword);

                // 4. Cập nhật khách hàng với mật khẩu đã mã hóa thông qua SecurityDataService
                await SecurityDataService.ResetCustomerPasswordAsync(customer.Email, hashedPassword);

                TempData["Message"] = "Đổi mật khẩu khách hàng thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ModelState.AddModelError("Error", "Hệ thống đang bận, Vui lòng thử lại sau");
                var model = await PartnerDataService.GetCustomerAsync(customerId);
                return View(model);
            }
        }
    }
}