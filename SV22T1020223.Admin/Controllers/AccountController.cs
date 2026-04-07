using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.Admin;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Security;

namespace SV22T1020223.Admin.Controllers
{
    /// <summary>
    /// Quản lý chức năng đăng nhập và tài khoản người dùng.
    /// </summary>
    public class AccountController : Controller
    {
        [Authorize]
        /// <summary>
        /// Hiển thị trang đăng nhập hệ thống.
        /// </summary>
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
            ViewBag.Username = username;
            if (string.IsNullOrWhiteSpace(username)||string.IsNullOrWhiteSpace(password)) 
            {
                ModelState.AddModelError("Error", "Nhap email va mat khau");
                return View();
            }
            string hashedPassword = CryptHelper.HashMD5(password);

            // Lay thong tin tai khoan dua vao ten dang nhap va mat khau da bam.
            var userAccount = await SecurityDataService.AuthorizeEmployeeAsync(username.Trim(), hashedPassword);
            if(userAccount == null) 
            {
                ModelState.AddModelError("Error", "Dang nhap that bai");
                return View();
            }

            //Tao thong tin de ghi tren giay chung nhan
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName= userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = (userAccount.RoleNames ?? "")
                    .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Trim())
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };

            //Tao giay chung nhan
            var principal = userData.CreatePrincipal();

            //Cap giay chung nhan
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,principal);
            return RedirectToAction("Index", "Home");


        }
        /// <summary>
        /// Thực hiện đăng xuất và chuyển về trang phù hợp.
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        /// <summary>
        /// Hiển thị trang đổi mật khẩu của người dùng.
        /// </summary>
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu cũ.");
            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới.");
            if (newPassword != confirmPassword)
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không khớp.");
            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < 6)
                ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới phải từ 6 ký tự trở lên.");

            if (!ModelState.IsValid)
                return View();

            var userData = User.GetUserData();
            var userName = userData?.UserName;
            if (string.IsNullOrWhiteSpace(userName))
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction(nameof(Login));
            }

            var oldHashed = CryptHelper.HashMD5(oldPassword.Trim());
            var account = await SecurityDataService.AuthorizeEmployeeAsync(userName, oldHashed);
            if (account == null)
            {
                ModelState.AddModelError(nameof(oldPassword), "Mật khẩu cũ không chính xác.");
                return View();
            }

            var newHashed = CryptHelper.HashMD5(newPassword.Trim());
            bool changed = await SecurityDataService.ChangePasswordAsync(userName, newHashed);
            if (!changed)
            {
                ModelState.AddModelError("", "Đổi mật khẩu không thành công.");
                return View();
            }

            TempData["Message"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Index", "Home");
        }
        public IActionResult AccessDenied() 
        {
            return View();
        }
    }
}