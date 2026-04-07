using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Partner;
using System.Buffers;

namespace SV22T1020223.Admin.Controllers
{
    [Authorize]
    /// <summary>
    /// Controller xử lý các chức năng quản lý khách hàng trong hệ thống.
    /// Bao gồm: hiển thị danh sách, tìm kiếm, thêm mới, cập nhật,
    /// xóa và thay đổi mật khẩu của khách hàng.
    /// </summary>
    public class CustomerController : Controller
    {
        /// Ten bien dung de luu dieu kien tim kiem khach hang trong session
        /// </summary>
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";
        /// <summary>
        /// Hiển thị danh sách khách hàng có phân trang và tìm kiếm.
        /// </summary>
        /// <param name="page">Trang dữ liệu cần hiển thị</param>
        /// <param name="searchValue">Giá trị tìm kiếm theo tên khách hàng</param>
        /// <returns>Trang danh sách khách hàng</returns>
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
        /// <summary>
        /// Tim kiem va tra ve ket qua
        /// </summary>
        /// <param name="page"></param>
        /// <param name="searchValue"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);
            return View(result);
        }


        /// <summary>
        /// Hiển thị form bổ sung khách hàng mới.
        /// </summary>
        /// <returns>Trang nhập thông tin khách hàng</returns>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung khách hàng";

            ViewBag.Provinces =
                await DictionaryDataService.ListProvincesAsync();

            return View("Edit", new Customer());
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin khách hàng.
        /// </summary>
        /// <param name="id">Mã khách hàng cần chỉnh sửa</param>
        /// <returns>Trang chỉnh sửa thông tin khách hàng</returns>
        public async Task<IActionResult> Edit(int id)
        {
            var data = await PartnerDataService.GetCustomerAsync(id);

            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật khách hàng";

            ViewBag.Provinces =
                await DictionaryDataService.ListProvincesAsync();

            return View(data);
        }

        /// <summary>
        /// Lưu thông tin khách hàng khi thêm mới hoặc cập nhật.
        /// </summary>
        /// <param name="model">Thông tin khách hàng</param>
        /// <returns>Chuyển về trang danh sách sau khi lưu</returns>
        [HttpPost]
        public async Task<IActionResult> Save(Customer model)
        {
            ViewBag.Provinces =
                await DictionaryDataService.ListProvincesAsync();

            if (!ModelState.IsValid)
                return View("Edit", model);

            if (model.CustomerID == 0)
            {
                await PartnerDataService.AddCustomerAsync(model);
            }
            else
            {
                await PartnerDataService.UpdateCustomerAsync(model);
            }

            return RedirectToAction("Index");
        }
        /// <summary>
        /// Luu du lieu vao co so du lieu
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data) 
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bo sung khach hang" : "Cap nhat thong tin khach hang";
                // Kiem tra du lieu dau vao
                //Su dung ModelState de luu tru thong bao loi
                //Yeu cau phai nhap ten, email, tinh thanh
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui long cho biet ten khach hang");
                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Nhap email cua khach hang");
                else if (!(await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID)))
                {
                    ModelState.AddModelError(nameof(data.Email), "Email nay da co nguoi su dung");

                }

                if (string.IsNullOrEmpty(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui long chon tinh/thanh");

                if (!ModelState.IsValid)
                    return View("Edit", data);


                //Hieu chinh du lieu truoc khi luu (tuy chon)

                if (string.IsNullOrEmpty(data.ContactName)) data.ContactName = data.CustomerName;
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (!string.IsNullOrWhiteSpace(data.Address)) data.Address = "";

                //Luu vao co so du lieu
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
                //Ghi log loi (Message, StackTrace) neu can
                ModelState.AddModelError("Error", "He thong dang ban vui long thu lai sau");
                return View("Edit", data);
            }
            
        }

        /// <summary>
        /// Hiển thị trang xác nhận xóa khách hàng.
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>Trang xác nhận xóa</returns>
        public async Task<IActionResult> Delete(int id)

        {
            if (Request.Method == "POST") 
            { 
                await PartnerDataService.DeleteCustomerAsync(id);
            return RedirectToAction("Index");
            }
            var data = await PartnerDataService.GetCustomerAsync(id);

            if (data == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = !(await PartnerDataService.IsUsedCustomerAsync(id));

            return View(data);
        }
        [HttpPost]
        public async Task<IActionResult> Delete(Customer model)
        {
            await PartnerDataService.DeleteCustomerAsync(model.CustomerID);

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị trang thay đổi mật khẩu của khách hàng.
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Trang đổi mật khẩu</returns>
        public async Task<IActionResult> ChangePassword(int id)
        {
            var data = await PartnerDataService.GetCustomerAsync(id);

            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Đổi mật khẩu khách hàng";

            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(int customerID, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không đúng");

                var data = await PartnerDataService.GetCustomerAsync(customerID);
                return View(data);
            }

            // TODO: xử lý đổi mật khẩu (nếu có hàm trong BusinessLayer)

            return RedirectToAction("Index");
        }
    }
}