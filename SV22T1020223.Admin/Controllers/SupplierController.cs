using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Partner;

namespace SV22T1020223.Admin.Controllers
{
    [Authorize]
    public class SupplierController : Controller
    {
        private const int PAGESIZE = 10;
        private const string SUPPLIER_SEARCH = "SupplierSearchInput";

        // Trang chính
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SUPPLIER_SEARCH);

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
            var result = await PartnerDataService.ListSuppliersAsync(input);

            ApplicationContext.SetSessionData(SUPPLIER_SEARCH, input);

            return View(result);
        }

        // Tạo mới
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung nhà cung cấp";
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View("Edit", new Supplier());
        }

        // Chỉnh sửa
        public async Task<IActionResult> Edit(int id)
        {
            var data = await PartnerDataService.GetSupplierAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật nhà cung cấp";
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Save(Supplier model)
        {
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            if (!ModelState.IsValid)
                return View("Edit", model);

            if (model.SupplierID == 0)
                await PartnerDataService.AddSupplierAsync(model);
            else
                await PartnerDataService.UpdateSupplierAsync(model);

            return RedirectToAction("Index");
        }

        // Xóa
        public async Task<IActionResult> Delete(int id)
        {
            var data = await PartnerDataService.GetSupplierAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa nhà cung cấp";
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Supplier model)
        {
            await PartnerDataService.DeleteSupplierAsync(model.SupplierID);
            return RedirectToAction("Index");
        }
    }
}