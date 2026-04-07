using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Partner;
using SV22T1020223.Shop.AppCodes;

namespace SV22T1020223.Shop.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Register() => View(new Customer());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Customer model, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                ModelState.AddModelError("", "Mật khẩu tối thiểu 6 ký tự.");
            if (password != confirmPassword)
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp.");
            if (string.IsNullOrWhiteSpace(model.CustomerName))
                ModelState.AddModelError(nameof(model.CustomerName), "Nhập họ tên.");
            if (string.IsNullOrWhiteSpace(model.Email))
                ModelState.AddModelError(nameof(model.Email), "Nhập email.");
            else if (!(await PartnerDataService.ValidatelCustomerEmailAsync(model.Email, 0)))
                ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");

            if (!ModelState.IsValid)
                return View(model);

            var hash = CryptHelper.HashMD5(password);
            await PartnerDataService.RegisterShopCustomerAsync(model, hash);
            TempData["Message"] = "Đăng ký thành công. Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Nhập email và mật khẩu.");
                return View();
            }

            var hash = CryptHelper.HashMD5(password);
            var customer = await PartnerDataService.AuthenticateShopCustomerAsync(email.Trim(), hash);
            if (customer == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View();
            }

            var user = new WebShopUser
            {
                UserId = customer.CustomerID.ToString(),
                UserName = customer.Email,
                DisplayName = string.IsNullOrWhiteSpace(customer.ContactName) ? customer.CustomerName : customer.ContactName,
                Email = customer.Email
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                user.CreatePrincipal());

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Search", "Product");
        }

        [Authorize(Roles = ShopRoles.Customer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [Authorize(Roles = ShopRoles.Customer)]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var id = User.GetCustomerId();
            if (id == null)
                return RedirectToAction(nameof(Login));
            var data = await PartnerDataService.GetCustomerAsync(id.Value);
            if (data == null)
                return RedirectToAction(nameof(Login));
            data.Password = null;
            return View(data);
        }

        [Authorize(Roles = ShopRoles.Customer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Customer model)
        {
            var id = User.GetCustomerId();
            if (id == null || id.Value != model.CustomerID)
                return RedirectToAction(nameof(Login));

            if (string.IsNullOrWhiteSpace(model.CustomerName))
                ModelState.AddModelError(nameof(model.CustomerName), "Nhập họ tên.");
            if (string.IsNullOrWhiteSpace(model.Email))
                ModelState.AddModelError(nameof(model.Email), "Nhập email.");
            else if (!(await PartnerDataService.ValidatelCustomerEmailAsync(model.Email, model.CustomerID)))
                ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");

            if (!ModelState.IsValid)
                return View(model);

            model.Password = null;
            await PartnerDataService.UpdateCustomerAsync(model);

            var user = new WebShopUser
            {
                UserId = model.CustomerID.ToString(),
                UserName = model.Email,
                DisplayName = string.IsNullOrWhiteSpace(model.ContactName) ? model.CustomerName : model.ContactName,
                Email = model.Email
            };
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                user.CreatePrincipal());

            TempData["Message"] = "Đã cập nhật thông tin.";
            return RedirectToAction(nameof(Profile));
        }

        [Authorize(Roles = ShopRoles.Customer)]
        [HttpGet]
        public IActionResult ChangePassword() => View();

        [Authorize(Roles = ShopRoles.Customer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var id = User.GetCustomerId();
            if (id == null)
                return RedirectToAction(nameof(Login));

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                ModelState.AddModelError("", "Mật khẩu mới tối thiểu 6 ký tự.");
            if (newPassword != confirmPassword)
                ModelState.AddModelError("", "Xác nhận mật khẩu không khớp.");

            var customer = await PartnerDataService.GetCustomerAsync(id.Value);
            if (customer == null)
                return RedirectToAction(nameof(Login));

            if (string.IsNullOrEmpty(currentPassword) ||
                !string.Equals(customer.Password, CryptHelper.HashMD5(currentPassword), StringComparison.Ordinal))
                ModelState.AddModelError("", "Mật khẩu hiện tại không đúng.");

            if (!ModelState.IsValid)
                return View();

            customer.Password = CryptHelper.HashMD5(newPassword);
            await PartnerDataService.UpdateCustomerAsync(customer);
            TempData["Message"] = "Đã đổi mật khẩu.";
            return RedirectToAction(nameof(Profile));
        }
    }
}
