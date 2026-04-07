using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Partner;

namespace SV22T1020223.Admin.Controllers
{
    [Authorize]
    public class ShipperController : Controller
    {
        private const int PAGESIZE = 10;
        private const string SHIPPER_SEARCH = "ShipperSearchInput";

        // Trang chính
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH);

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
            var result = await PartnerDataService.ListShippersAsync(input);

            ApplicationContext.SetSessionData(SHIPPER_SEARCH, input);

            return View(result);
        }

        // Thêm mới
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";
            return View("Edit", new Shipper());
        }

        // Chỉnh sửa
        public async Task<IActionResult> Edit(int id)
        {
            var data = await PartnerDataService.GetShipperAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật người giao hàng";
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Save(Shipper model)
        {
            if (!ModelState.IsValid)
                return View("Edit", model);

            if (model.ShipperID == 0)
                await PartnerDataService.AddShipperAsync(model);
            else
                await PartnerDataService.UpdateShipperAsync(model);

            return RedirectToAction("Index");
        }
        [HttpPost]
        public async Task<IActionResult> SaveData(Shipper data)
        {
            try
            {
                ViewBag.Title = data.ShipperID == 0 ? "Bo sung khach hang" : "Cap nhat thong tin khach hang";
                // Kiem tra du lieu dau vao
                //Su dung ModelState de luu tru thong bao loi
                //Yeu cau phai nhap ten, email, tinh thanh
                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Vui long cho biet ten khach hang");
                

                if (string.IsNullOrEmpty(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui long chon tinh/thanh");

                if (!ModelState.IsValid)
                    return View("Edit", data);


         

                //Luu vao co so du lieu
                if (data.ShipperID == 0)
                {
                    await PartnerDataService.AddShipperAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateShipperAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                //Ghi log loi (Message, StackTrace) neu can
                ModelState.AddModelError("Error", "He thong dang ban vui long thu lai sau");
                return View("Edit", data);
            }

        }
        // Xóa
        public async Task<IActionResult> Delete(int id)
        {
            var data = await PartnerDataService.GetShipperAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa người giao hàng";
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Shipper model)
        {
            await PartnerDataService.DeleteShipperAsync(model.ShipperID);
            return RedirectToAction("Index");
        }
    }
}