using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Sales;
using SV22T1020223.Shop.AppCodes;

namespace SV22T1020223.Shop.Controllers
{
    [Authorize(Roles = ShopRoles.Customer)]
    public class OrderController : Controller
    {
        public async Task<IActionResult> Index(int page = 1)
        {
            var customerId = User.GetCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            var input = new PaginationSearchInput
            {
                Page = page,
                PageSize = ApplicationContext.PageSize,
                SearchValue = ""
            };
            var data = await SalesDataService.ListOrdersByCustomerAsync(customerId.Value, input);
            return View(data);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var customerId = User.GetCustomerId();
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return NotFound();
            if (order.CustomerID != customerId)
                return Forbid();

            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
            {
                TempData["Message"] = "Giỏ hàng trống.";
                return RedirectToAction("Index", "Cart");
            }
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string deliveryProvince, string deliveryAddress)
        {
            var customerId = User.GetCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Create)) });

            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
            {
                TempData["Message"] = "Giỏ hàng trống.";
                return RedirectToAction("Index", "Cart");
            }

            if (string.IsNullOrWhiteSpace(deliveryAddress))
            {
                TempData["Message"] = "Nhập địa chỉ giao hàng.";
                return RedirectToAction(nameof(Create));
            }

            var fullAddress = string.IsNullOrWhiteSpace(deliveryProvince)
                ? deliveryAddress.Trim()
                : $"{deliveryProvince.Trim()} — {deliveryAddress.Trim()}";

            var order = new Order
            {
                CustomerID = customerId,
                DeliveryAddress = fullAddress
            };

            int orderId = await SalesDataService.AddOrderAsync(order);
            foreach (var line in cart)
            {
                line.OrderID = orderId;
                await SalesDataService.AddDetailAsync(line);
            }

            ShoppingCartService.ClearCart();
            TempData["Message"] = "Đặt hàng thành công.";
            return RedirectToAction(nameof(Detail), new { id = orderId });
        }
    }
}
