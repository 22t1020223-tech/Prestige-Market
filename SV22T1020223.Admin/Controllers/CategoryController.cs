using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Catalog;
using SV22T1020223.Models.Common;

namespace SV22T1020223.Admin.Controllers
{
    [Authorize]
    public class CategoryController : Controller
    {
        private const int PAGESIZE = 10;
        private const string CATEGORY_SEARCH = "CategorySearchInput";

        // Trang chính
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CATEGORY_SEARCH);

            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            return View(input);
        }

        // Tìm kiếm
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await CatalogDataService.ListCategoriesAsync(input);

            ApplicationContext.SetSessionData(CATEGORY_SEARCH, input);

            return View(result);
        }

        // Thêm mới
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung loại hàng";
            return View("Edit", new Category());
        }

        // Chỉnh sửa
        public async Task<IActionResult> Edit(int id)
        {
            var data = await CatalogDataService.GetCategoryAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật loại hàng";
            return View(data);
        }

        // Lưu dữ liệu
        [HttpPost]
        public async Task<IActionResult> Save(Category model)
        {
            if (!ModelState.IsValid)
                return View("Edit", model);

            if (model.CategoryID == 0)
                await CatalogDataService.AddCategoryAsync(model);
            else
                await CatalogDataService.UpdateCategoryAsync(model);

            return RedirectToAction("Index");
        }

        // Xóa
        public async Task<IActionResult> Delete(int id)
        {
            var data = await CatalogDataService.GetCategoryAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa loại hàng";
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Category model)
        {
            await CatalogDataService.DeleteCategoryAsync(model.CategoryID);
            return RedirectToAction("Index");
        }
    }
}