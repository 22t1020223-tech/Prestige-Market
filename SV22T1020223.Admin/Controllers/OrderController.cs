using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.Admin;
using SV22T1020223.Admin.AppCodes;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Catalog;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Partner;
using SV22T1020223.Models.Sales;

namespace SV22T1020223.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>

    [Authorize(Roles = $"{WebUserRoles.Sales},{WebUserRoles.Administrator}")]
    public class OrderController : Controller
    {
        /// <summary>
        /// Giao diện nhập liệu vào tìm kiếm đơn hàng và hiển thị kết quả tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            ViewBag.Title = "Quản lý đơn hàng";
            return View();
        }

        /// <summary>
        /// Tìm kiếm đơn hàng theo từ khóa.
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.PageSize <= 0)
                input.PageSize = 20;
            if (input.Page < 1)
                input.Page = 1;
            input.SearchValue ??= string.Empty;

            var result = await SalesDataService.ListOrdersAsync(input);
            ViewBag.Title = "Tìm kiếm đơn hàng";
            return View(result);
        }

        /// <summary>
        /// Hiển thị chi tiết một đơn hàng và các chức năng xử lý khác
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xem chi tiết.</param>
        public async Task<IActionResult> Detail(int id)
        {
            if (id <= 0)
                return NotFound();

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return NotFound();

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Title = "Chi tiết đơn hàng";
            ViewBag.OrderID = id;
            return View(order);
        }

        #region tao don hang
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        /// <summary>
        /// Giao diện cung cấp các chức năng nghiệp vụ lập đơn hàng mới.
        /// </summary>
        public async Task<IActionResult> Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH)
                ?? new ProductSearchInput { PageSize = 20, Page = 1 };

            if (input.PageSize <= 0)
                input.PageSize = 20;
            if (input.Page < 1)
                input.Page = 1;
            input.SearchValue ??= string.Empty;

            var customers = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput
            {
                PageSize = 500,
                Page = 1,
                SearchValue = string.Empty
            });

            ViewBag.Title = "Lập đơn hàng";
            ViewBag.Customers = customers?.DataItems ?? new List<Customer>();
            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            if (input.PageSize <= 0)
                input.PageSize = 20;
            if (input.Page < 1)
                input.Page = 1;

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng đã ngừng kinh doanh"));

            var salePrice = product.Price;
            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var item = new OrderDetailViewInfo()
            {
                ProductID = productID,
                Quantity = quantity,
                SalePrice = salePrice,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            };
            ShoppingCartService.AddItemCart(item);
            return Json(new ApiResult(1, "Đã thêm vào giỏ hàng"));
        }

        /// <summary>
        /// Hiển thị trang xác nhận xóa đơn hàng.
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xóa.</param>
        public IActionResult Delete(int id)
        {
            ViewBag.Title = "Xóa đơn hàng";
            ViewBag.OrderID = id;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "Mã đơn hàng không hợp lệ."));

            var deleted = await SalesDataService.DeleteOrderAsync(id);
            if (!deleted)
                return Json(new ApiResult(0, "Xóa đơn hàng không thành công."));

            return Json(new ApiResult(1, "Đã xóa đơn hàng."));
        }

        /// <summary>
        /// Cập nhật thông tin (số lượng, giá bán) của một mặt hàng
        /// trong giỏ hàng hoặc trong một đơn hàng
        /// </summary>
        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            if (item == null)
                return Content("");
            return PartialView(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1));
        }

        /// <summary>
        /// Xóa một sản phẩm khỏi giỏ hàng hoặc đơn hàng.
        /// </summary>
        public async Task<IActionResult> DeleteCartItem(int productId = 0)
        {
            if (Request.Method == "POST")
            {
                if (productId <= 0)
                    return Json(new ApiResult(0, "Mã sản phẩm không hợp lệ."));

                bool hasApprovedOrder = await SalesDataService.HasProductInApprovedOrdersAsync(productId);
                if (hasApprovedOrder)
                    return Json(new ApiResult(0, "Sản phẩm đang nằm trong đơn hàng đã duyệt, không thể xóa khỏi giỏ hàng."));

                ShoppingCartService.RemoveItemCart(productId);
                return Json(new ApiResult(1, "Xóa thành công."));
            }
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        /// <summary>
        /// Xóa toàn bộ sản phẩm trong giỏ hàng hiện tại.
        /// </summary>
        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1));
            }
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng trống"));

            if (customerID <= 0)
                return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));

            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            var order = new Order()
            {
                CustomerID = customerID,
                DeliveryProvince = province,
                DeliveryAddress = address.Trim()
            };

            int orderID = await SalesDataService.AddOrderAsync(order);

            foreach (var line in cart)
            {
                var detail = new OrderDetail
                {
                    OrderID = orderID,
                    ProductID = line.ProductID,
                    Quantity = line.Quantity,
                    SalePrice = line.SalePrice
                };
                await SalesDataService.AddDetailAsync(detail);
            }

            ShoppingCartService.ClearCart();
            return Json(new ApiResult(orderID, "Tạo đơn thành công"));
        }

        /// <summary>
        /// Duyệt đơn hàng (cập nhật trạng thái thành "Đã duyệt").
        /// </summary>
        /// <param name="id">Mã đơn hàng cần chấp nhận.</param>
        #endregion
        public IActionResult Accept(int id)
        {
            if (id <= 0)
                return BadRequest();

            ViewBag.Title = "Duyệt đơn hàng";
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> AcceptConfirmed(int id)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "Mã đơn hàng không hợp lệ."));

            var userData = User.GetUserData();
            int employeeID = 0;
            
            if (userData != null && !string.IsNullOrEmpty(userData.UserId))
            {
                int.TryParse(userData.UserId, out employeeID);
            }

            var accepted = await SalesDataService.AcceptOrderAsync(id, employeeID);
            if (!accepted)
                return Json(new ApiResult(0, "Không thể duyệt đơn hàng. Đơn hàng đã được xử lý hoặc không tồn tại."));

            return Json(new ApiResult(1, "Đơn hàng đã được duyệt thành công. Hệ thống đăng tải lại..."));
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Đang giao".
        /// </summary>
        /// <param name="id">Mã đơn hàng đang giao.</param>
        public async Task<IActionResult> Shipping(int id)
        {
            if (id <= 0)
                return BadRequest();

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return NotFound();

            var shippers = await PartnerDataService.ListShippersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 500,
                SearchValue = string.Empty
            });

            ViewBag.OrderID = id;
            ViewBag.Shippers = shippers.DataItems;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> ShippingConfirmed(int id, int shipperID)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "Mã đơn hàng không hợp lệ."));
            if (shipperID <= 0)
                return Json(new ApiResult(0, "Vui lòng chọn người giao hàng."));

            var shipped = await SalesDataService.ShipOrderAsync(id, shipperID);
            if (!shipped)
                return Json(new ApiResult(0, "Không thể chuyển giao đơn hàng. Đơn hàng phải ở trạng thái đã duyệt."));

            return Json(new ApiResult(1, "Đã ghi nhận chuyển hàng cho shipper."));
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Hoàn thành".
        /// </summary>
        /// <param name="id">Mã đơn hàng hoàn thành.</param>
        public IActionResult Finish(int id)
        {
            if (id <= 0)
                return BadRequest();
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> FinishConfirmed(int id)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "Mã đơn hàng không hợp lệ."));

            var completed = await SalesDataService.CompleteOrderAsync(id);
            if (!completed)
                return Json(new ApiResult(0, "Không thể hoàn tất đơn hàng. Đơn hàng phải ở trạng thái đang giao."));

            return Json(new ApiResult(1, "Đã ghi nhận hoàn tất đơn hàng."));
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Từ chối".
        /// </summary>
        /// <param name="id">Mã đơn hàng cần từ chối.</param>
        public IActionResult Reject(int id)
        {
            if (id <= 0)
                return BadRequest();
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> RejectConfirmed(int id)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "Mã đơn hàng không hợp lệ."));

            var userData = User.GetUserData();
            int employeeID = 0;
            if (userData != null && !string.IsNullOrEmpty(userData.UserId))
                int.TryParse(userData.UserId, out employeeID);

            var rejected = await SalesDataService.RejectOrderAsync(id, employeeID);
            if (!rejected)
                return Json(new ApiResult(0, "Không thể từ chối đơn hàng. Chỉ đơn mới tạo mới được từ chối."));

            return Json(new ApiResult(1, "Đã từ chối đơn hàng."));
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Hủy".
        /// </summary>
        /// <param name="id">Mã đơn hàng cần hủy.</param>
        public IActionResult Cancel(int id)
        {
            if (id <= 0)
                return BadRequest();
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "Mã đơn hàng không hợp lệ."));

            var cancelled = await SalesDataService.CancelOrderAsync(id);
            if (!cancelled)
                return Json(new ApiResult(0, "Không thể hủy đơn hàng. Chỉ đơn mới tạo hoặc đã duyệt mới được hủy."));

            return Json(new ApiResult(1, "Đã hủy đơn hàng."));
        }
    }
}

