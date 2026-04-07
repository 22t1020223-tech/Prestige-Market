using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Catalog;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Partner;

namespace SV22T1020223.Admin.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";
        private const string PRODUCT_IMAGE_FOLDER = "images/products";

        private async Task LoadLookupDataAsync()
        {
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 500,
                SearchValue = ""
            });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 500,
                SearchValue = ""
            });
        }

        // Trang chính
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Quản lý mặt hàng";

            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);

            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }

            await LoadLookupDataAsync();

            return View(input);
        }

        // Tìm kiếm
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;
            if (input.MinPrice < 0) input.MinPrice = 0;
            if (input.MaxPrice < 0) input.MaxPrice = 0;
            if (input.MaxPrice > 0 && input.MinPrice > input.MaxPrice)
                (input.MinPrice, input.MaxPrice) = (input.MaxPrice, input.MinPrice);
            input.SearchValue ??= string.Empty;

            var result = await CatalogDataService.ListProductsAsync(input);

            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            return View(result);
        }

        // Thêm
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Thêm mặt hàng";

            await LoadLookupDataAsync();
            ViewBag.ProductPhotos = new List<ProductPhoto>();
            ViewBag.ProductAttributes = new List<ProductAttribute>();

            return View("Edit", new Product() { IsSelling = true });
        }

        // Sửa
        public async Task<IActionResult> Edit(int id)
        {
            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật mặt hàng";

            await LoadLookupDataAsync();
            ViewBag.ProductID = id;
            ViewBag.ProductPhotos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.ProductAttributes = await CatalogDataService.ListAttributesAsync(id);

            return View(data);
        }

        // Lưu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Product model, IFormFile? uploadPhoto)
        {
            model.ProductName = (model.ProductName ?? "").Trim();
            model.Unit = (model.Unit ?? "").Trim();
            model.ProductDescription = (model.ProductDescription ?? "").Trim();

            if (string.IsNullOrWhiteSpace(model.ProductName))
                ModelState.AddModelError(nameof(model.ProductName), "Vui lòng nhập tên mặt hàng.");
            if (string.IsNullOrWhiteSpace(model.Unit))
                ModelState.AddModelError(nameof(model.Unit), "Vui lòng nhập đơn vị tính.");
            if (model.Price < 0)
                ModelState.AddModelError(nameof(model.Price), "Giá bán không hợp lệ.");

            if (!ModelState.IsValid)
            {
                await LoadLookupDataAsync();
                ViewBag.ProductPhotos = model.ProductID > 0
                    ? await CatalogDataService.ListPhotosAsync(model.ProductID)
                    : new List<ProductPhoto>();
                ViewBag.ProductAttributes = model.ProductID > 0
                    ? await CatalogDataService.ListAttributesAsync(model.ProductID)
                    : new List<ProductAttribute>();

                return View("Edit", model);
            }

            if (uploadPhoto != null)
            {
                string fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                string folder = Path.Combine(ApplicationContext.WWWRootPath, PRODUCT_IMAGE_FOLDER);
                Directory.CreateDirectory(folder);

                string filePath = Path.Combine(folder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                model.Photo = fileName;
            }

            model.Photo = string.IsNullOrWhiteSpace(model.Photo) ? "nophoto.png" : model.Photo;
            model.ProductDescription ??= string.Empty;

            if (model.ProductID == 0)
            {
                await CatalogDataService.AddProductAsync(model);
                TempData["Message"] = "Đã thêm mặt hàng mới.";
            }
            else
            {
                await CatalogDataService.UpdateProductAsync(model);
                TempData["Message"] = "Đã cập nhật mặt hàng.";
            }

            return RedirectToAction("Index");
        }

        // Xóa
        public async Task<IActionResult> Delete(int id)
        {
            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 500,
                SearchValue = ""
            });
            var suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 500,
                SearchValue = ""
            });
            ViewBag.CategoryName = categories.DataItems.FirstOrDefault(c => c.CategoryID == data.CategoryID)?.CategoryName ?? "";
            ViewBag.SupplierName = suppliers.DataItems.FirstOrDefault(s => s.SupplierID == data.SupplierID)?.SupplierName ?? "";

            ViewBag.Title = "Xóa mặt hàng";
            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Product model)
        {
            bool deleted = await CatalogDataService.DeleteProductAsync(model.ProductID);
            if (!deleted)
            {
                TempData["Message"] = "Không thể xóa mặt hàng vì đang phát sinh dữ liệu liên quan.";
                return RedirectToAction(nameof(Delete), new { id = model.ProductID });
            }
            TempData["Message"] = "Đã xóa mặt hàng.";
            return RedirectToAction("Index");
        }

        // =========================
        // Product photos
        // =========================
        public async Task<IActionResult> CreatePhoto(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.Title = "Bổ sung ảnh mặt hàng";
            ViewBag.ProductName = product.ProductName;
            return View("EditPhoto", new ProductPhoto
            {
                ProductID = id,
                DisplayOrder = 1,
                IsHidden = false
            });
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            var photo = await CatalogDataService.GetPhotoAsync(photoId);
            if (photo == null || photo.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.Title = "Cập nhật ảnh mặt hàng";
            ViewBag.ProductName = product.ProductName;
            return View("EditPhoto", photo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePhoto(ProductPhoto model, IFormFile? uploadPhoto, string? oldPhoto)
        {
            var product = await CatalogDataService.GetProductAsync(model.ProductID);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.ProductName = product.ProductName;
            ViewBag.Title = model.PhotoID == 0 ? "Bổ sung ảnh mặt hàng" : "Cập nhật ảnh mặt hàng";

            if (model.DisplayOrder < 1)
                model.DisplayOrder = 1;
            model.Description ??= string.Empty;

            if (uploadPhoto != null)
            {
                string fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                string folder = Path.Combine(ApplicationContext.WWWRootPath, PRODUCT_IMAGE_FOLDER);
                Directory.CreateDirectory(folder);
                string filePath = Path.Combine(folder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                model.Photo = fileName;
            }
            else
            {
                model.Photo = string.IsNullOrWhiteSpace(oldPhoto) ? model.Photo : oldPhoto;
            }

            if (string.IsNullOrWhiteSpace(model.Photo))
                ModelState.AddModelError(nameof(model.Photo), "Vui lòng chọn ảnh.");

            if (!ModelState.IsValid)
                return View("EditPhoto", model);

            if (model.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(model);
            else
                await CatalogDataService.UpdatePhotoAsync(model);

            return RedirectToAction(nameof(Edit), new { id = model.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            var photo = await CatalogDataService.GetPhotoAsync(photoId);
            if (photo == null || photo.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.ProductName = product.ProductName;
            return View("DeletePhotos", photo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePhoto(ProductPhoto model)
        {
            await CatalogDataService.DeletePhotoAsync(model.PhotoID);
            return RedirectToAction(nameof(Edit), new { id = model.ProductID });
        }

        // =========================
        // Product attributes
        // =========================
        public async Task<IActionResult> CreateAttribute(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.Title = "Bổ sung thuộc tính";
            ViewBag.ProductName = product.ProductName;
            return View("EditAttribute", new ProductAttribute
            {
                ProductID = id,
                DisplayOrder = 1
            });
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            var attribute = await CatalogDataService.GetAttributeAsync(attributeId);
            if (attribute == null || attribute.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.Title = "Cập nhật thuộc tính";
            ViewBag.ProductName = product.ProductName;
            return View("EditAttribute", attribute);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAttribute(ProductAttribute model)
        {
            var product = await CatalogDataService.GetProductAsync(model.ProductID);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.ProductName = product.ProductName;
            ViewBag.Title = model.AttributeID == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";

            model.AttributeName = (model.AttributeName ?? "").Trim();
            model.AttributeValue = (model.AttributeValue ?? "").Trim();
            if (string.IsNullOrWhiteSpace(model.AttributeName))
                ModelState.AddModelError(nameof(model.AttributeName), "Vui lòng nhập tên thuộc tính.");
            if (string.IsNullOrWhiteSpace(model.AttributeValue))
                ModelState.AddModelError(nameof(model.AttributeValue), "Vui lòng nhập giá trị thuộc tính.");
            if (model.DisplayOrder < 1)
                model.DisplayOrder = 1;

            if (!ModelState.IsValid)
                return View("EditAttribute", model);

            if (model.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(model);
            else
                await CatalogDataService.UpdateAttributeAsync(model);

            return RedirectToAction(nameof(Edit), new { id = model.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            var attribute = await CatalogDataService.GetAttributeAsync(attributeId);
            if (attribute == null || attribute.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.ProductName = product.ProductName;
            return View("DeleteAttributes", attribute);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttribute(ProductAttribute model)
        {
            await CatalogDataService.DeleteAttributeAsync(model.AttributeID);
            return RedirectToAction(nameof(Edit), new { id = model.ProductID });
        }
    }
}