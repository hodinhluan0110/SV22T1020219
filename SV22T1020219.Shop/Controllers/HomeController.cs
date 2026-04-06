using Microsoft.AspNetCore.Mvc;
using SV22T1020219.BusinessLayers;
using SV22T1020219.Models.Catalog;
using SV22T1020219.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020219.Shop.Controllers
{
    public class HomeController : Controller
    {
        // Chuyển toàn bộ tham số tìm kiếm và phân trang sang Trang chủ
        // Mình đã thêm minPrice và maxPrice vào tham số của hàm Index
        public async Task<IActionResult> Index(int categoryId = 0, string searchValue = "", int page = 1, decimal minPrice = 0, decimal maxPrice = 0)
        {
            int pageSize = 20; // 12 sản phẩm 1 trang

            // 1. Lấy danh mục
            var catInput = new PaginationSearchInput { Page = 1, PageSize = 0, SearchValue = "" };
            var categoryResult = await CatalogDataService.ListCategoriesAsync(catInput);
            ViewBag.Categories = categoryResult.DataItems;

            // 2. Lấy sản phẩm
            var prodInput = new ProductSearchInput
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue ?? "",
                CategoryID = categoryId,
                SupplierID = 0,
                 MinPrice = minPrice,
                 MaxPrice = maxPrice
            };

            var productResult = await CatalogDataService.ListProductsAsync(prodInput);

            // Gửi dữ liệu ngược lại View để hiển thị giữ lại giá trị đã nhập
            ViewBag.SearchValue = searchValue;
            ViewBag.CategoryID = categoryId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            return View(productResult);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public async Task<IActionResult> Details(int id)
        {
            // Gọi Database lấy thông tin 1 sản phẩm
            var product = await CatalogDataService.GetProductAsync(id);

            // Nếu sản phẩm không tồn tại thì đuổi về trang chủ
            if (product == null) return RedirectToAction("Index");

            // Trả về view Details
            return View(product);
        }
    }
}