using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Sales;
using SV22T1020223.Shop.AppCodes;

namespace SV22T1020223.Shop.Controllers
{
    public class CartController : Controller
    {
        public IActionResult Index()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
        {
            if (quantity <= 0)
            {
                TempData["Message"] = "Số lượng không hợp lệ.";
                return RedirectToLocalOrCart(returnUrl);
            }

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
            {
                TempData["Message"] = "Không tìm thấy mặt hàng.";
                return RedirectToLocalOrCart(returnUrl);
            }
            if (!product.IsSelling)
            {
                TempData["Message"] = "Mặt hàng ngừng kinh doanh.";
                return RedirectToLocalOrCart(returnUrl);
            }
            if (string.IsNullOrWhiteSpace(product.ProductName))
            {
                TempData["Message"] = "Mặt hàng chưa có tên hợp lệ, không thể thêm vào giỏ.";
                return RedirectToLocalOrCart(returnUrl);
            }

            var item = new OrderDetailViewInfo
            {
                ProductID = productId,
                Quantity = quantity,
                SalePrice = product.Price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = string.IsNullOrEmpty(product.Photo) ? "no-image.png" : product.Photo
            };
            ShoppingCartService.AddItemCart(item);
            TempData["Message"] = "Đã thêm vào giỏ hàng.";
            return RedirectToLocalOrCart(returnUrl);
        }

        private IActionResult RedirectToLocalOrCart(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int productId, int quantity)
        {
            if (quantity <= 0)
                return RedirectToAction(nameof(Index));

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null || !product.IsSelling || string.IsNullOrWhiteSpace(product.ProductName))
            {
                TempData["Message"] = "Mặt hàng không còn hợp lệ.";
                ShoppingCartService.RemoveItemCart(productId);
                return RedirectToAction(nameof(Index));
            }

            ShoppingCartService.UpdateCartItem(productId, quantity, product.Price);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            ShoppingCartService.RemoveItemCart(productId);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            ShoppingCartService.ClearCart();
            TempData["Message"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

    }
}
